using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Merchant.Features.ShopFoundation.Editor
{
    public static class SetupEvaluationSlice
    {
        [MenuItem("Tools/Merchant/Foundation/Set Up Evaluation Slice")]
        public static void Setup()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorUtility.scriptCompilationFailed)
                throw new InvalidOperationException("Exit Play and resolve compilation before setup");
            for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
                if (UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).isDirty)
                    throw new InvalidOperationException("Save your scene changes before setup");
            ShopCsvImporter.Import();
            AddVisualTarget(BuildMerchantShop.Prefabs + "/Item.prefab");
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (scene.path != BuildMerchantShop.ScenePath) scene = EditorSceneManager.OpenScene(BuildMerchantShop.ScenePath);
            var app = UnityEngine.Object.FindFirstObjectByType<ShopApplication>();
            if (!app) throw new InvalidOperationException("Shared scene composition missing");
            app.catalog = AssetDatabase.LoadAssetAtPath<ShopCatalog>(ShopCsvImporter.Output);
            var lens = app.input.tools.OfType<MagnifierObject>().Single();
            lens.toolId = app.catalog.database.tools.First(t => t.action == "appraise").id;
            lens.label.rectTransform.sizeDelta = new Vector2(150, 34);
            var workbench = app.GetComponent<EffectWorkbench>();
            if (!workbench) workbench = app.gameObject.AddComponent<EffectWorkbench>();
            workbench.app = app;workbench.tool = lens;
            var presenter = app.GetComponent<CueFeedbackPresenter>();
            if (!presenter) presenter = app.gameObject.AddComponent<CueFeedbackPresenter>();
            presenter.enabled = false;presenter.app = app;
            presenter.catalog = AssetDatabase.LoadAssetAtPath<FeedbackCueCatalog>(ShopCueImporter.Output);
            if (!presenter.catalog) throw new InvalidOperationException("Feedback catalog missing");
            var channel = app.transform.Find("Feedback Audio");
            if (!channel)
            {
                channel = new GameObject("Feedback Audio", typeof(AudioSource)).transform;
                channel.SetParent(app.transform, false);
            }
            var audio = channel.GetComponent<AudioSource>();
            audio.playOnAwake = false;audio.loop = false;audio.spatialBlend = 0;
            presenter.audioSource = audio;presenter.enabled = true;
            EditorUtility.SetDirty(app);EditorUtility.SetDirty(lens);EditorUtility.SetDirty(workbench);EditorUtility.SetDirty(presenter);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Shared scene save failed");
            Selection.activeGameObject = app.gameObject;
        }

        static void AddVisualTarget(string path)
        {
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var item = root.GetComponent<ItemObject>();
                if (!item || !item.icon || !item.label) throw new InvalidOperationException("Item prefab bindings missing");
                var target = root.GetComponent<FeedbackTarget>();
                if (!target) target = root.AddComponent<FeedbackTarget>();
                if (!target.visual)
                {
                    var visual = new GameObject("Visual", typeof(RectTransform)).GetComponent<RectTransform>();
                    visual.SetParent(root.transform, false);visual.anchorMin = Vector2.zero;visual.anchorMax = Vector2.one;
                    visual.offsetMin = visual.offsetMax = Vector2.zero;
                    item.icon.transform.SetParent(visual, false);item.label.transform.SetParent(visual, false);
                    target.visual = visual;
                }
                if (!PrefabUtility.SaveAsPrefabAsset(root, path)) throw new InvalidOperationException("Item prefab save failed");
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
    }
}
