using System;
using System.IO;
using Merchant.Features.Trading;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Merchant.Features.DayCycle.Editor
{
    public static class BuildDailyShop
    {
        public const string ScenePath = "Assets/Merchant/Scenes/Integration/P5_DailyShop.unity";
        public const string SettingsPath = "Assets/Merchant/Data/DayCycle/DefaultRun.asset";
        public const string PrefabPath = "Assets/Merchant/Prefabs/DayCycle/DailyTradingPanel.prefab";
        const string Source = "Assets/Merchant/Scenes/Integration/P4_ConfigurableShop.unity";
        static Font font;
        [MenuItem("Tools/Merchant/P5/Open or Create Daily Shop")]
        public static void OpenOrCreate()
        {
            RequireIdle();
            if (File.Exists(ScenePath)) { EditorSceneManager.OpenScene(ScenePath); return; }
            Build();
        }
        static void RequireIdle()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Exit Play Mode first");
            for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
                if (UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).isDirty) throw new InvalidOperationException("Save current scene changes first");
        }
        public static string Build()
        {
            RequireIdle();
            foreach (var path in new[] { ScenePath, SettingsPath, PrefabPath }) if (File.Exists(path)) throw new IOException("Refusing to overwrite: " + path);
            if (!File.Exists(Source)) throw new FileNotFoundException("P4 configurable scene is missing");
            Folder("Assets/Merchant/Data/DayCycle"); Folder("Assets/Merchant/Prefabs/DayCycle");
            if (!AssetDatabase.CopyAsset(Source, ScenePath)) throw new IOException("Cannot copy P4 scene");
            var scene = EditorSceneManager.OpenScene(ScenePath);
            var layout = UnityEngine.Object.FindFirstObjectByType<TradeWorkbench>();
            if (!layout || !layout.scenario || !layout.customerPresenter) throw new InvalidOperationException("P4 scenario/presenter wiring is missing");
            layout.enabled = false; PrefabUtility.RecordPrefabInstancePropertyModifications(layout);
            var oldRelay = layout.GetComponent<TradeEventRelay>();
            if (oldRelay) { oldRelay.enabled = false; PrefabUtility.RecordPrefabInstancePropertyModifications(oldRelay); }
            var run = ScriptableObject.CreateInstance<DailyRunSettings>();
            run.startingGold = layout.scenario.startingGold; run.dailyLivingCost = 15; run.maxOwnedItems = 6;
            run.dayTemplates = new[] { layout.scenario }; run.repeatLastDay = true;
            var error = run.ConfigurationError(); if (error != null) throw new InvalidOperationException(error);
            AssetDatabase.CreateAsset(run, SettingsPath);
            var daily = layout.gameObject.AddComponent<DailyShopWorkbench>(); daily.layout = layout; daily.settings = run;
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            daily.dayLabel = layout.transform.Find("Phase").GetComponent<Text>(); daily.dayLabel.text = "DAY 1 / TRADING / living cost 15 G";
            daily.dayLabel.rectTransform.sizeDelta = new Vector2(560, 25);
            daily.endDayButton = Button("END DAY", layout.transform, new Vector2(750, -440), new Vector2(350, 42));
            var modal = Box("Day Settlement", layout.transform, Vector2.zero, new Vector2(1920,1080), new Color(.08f,.13f,.11f));
            modal.GetComponent<Image>().raycastTarget = true; daily.settlementPanel = modal.gameObject;
            daily.settlementText = TextAt("Summary", modal, "DAY SETTLEMENT", new Vector2(0, 80), new Vector2(1450,760), 30);
            daily.nextDayButton = Button("NEXT DAY", modal, new Vector2(0, -400), new Vector2(420, 70));
            modal.gameObject.SetActive(false);
            // The prefab contains only UI. World anchor remains a scene-specific override.
            var presenter = layout.customerPresenter; layout.customerPresenter = null;
            PrefabUtility.SaveAsPrefabAssetAndConnect(layout.gameObject, PrefabPath, InteractionMode.AutomatedAction);
            layout.customerPresenter = presenter; PrefabUtility.RecordPrefabInstancePropertyModifications(layout);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Cannot save P5 scene");
            Selection.activeObject = run; return ScenePath;
        }
        static void Folder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            var parent = Path.GetDirectoryName(path).Replace('\\','/'); Folder(parent);
            if (string.IsNullOrEmpty(AssetDatabase.CreateFolder(parent, Path.GetFileName(path)))) throw new IOException("Cannot create " + path);
        }
        static RectTransform Box(string name, Transform parent, Vector2 pos, Vector2 size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image)); var r = (RectTransform)go.transform;
            r.SetParent(parent, false); r.anchorMin = r.anchorMax = r.pivot = new Vector2(.5f,.5f); r.anchoredPosition = pos; r.sizeDelta = size;
            go.GetComponent<Image>().color = color; go.GetComponent<Image>().raycastTarget = false; return r;
        }
        static Text TextAt(string name, Transform parent, string value, Vector2 pos, Vector2 size, int fontSize)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text)); var r = (RectTransform)go.transform;
            r.SetParent(parent, false); r.anchorMin = r.anchorMax = r.pivot = new Vector2(.5f,.5f); r.anchoredPosition = pos; r.sizeDelta = size;
            var text = go.GetComponent<Text>(); text.font = font; text.text = value; text.fontSize = fontSize;
            text.color = new Color(.94f,.89f,.77f); text.alignment = TextAnchor.MiddleCenter; text.raycastTarget = false; return text;
        }
        static Button Button(string name, Transform parent, Vector2 pos, Vector2 size)
        {
            var r = Box(name, parent, pos, size, new Color(.32f,.44f,.35f)); var image = r.GetComponent<Image>(); image.raycastTarget = true;
            var button = r.gameObject.AddComponent<UnityEngine.UI.Button>(); button.targetGraphic = image;
            TextAt("Label", r, name, Vector2.zero, size - new Vector2(10,4), 22); return button;
        }
    }
}
