using System;
using System.IO;
using Merchant.Rules;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Merchant.Features.ItemInteraction.Editor
{
    public static class BuildItemInteractionSandbox
    {
        public const string ScenePath = "Assets/Merchant/Sandbox/ItemInteraction/P3_ItemInteraction.unity";
        const string DataRoot = "Assets/Merchant/Data/ItemInteraction";
        static Font font;
        static Transform canvasRoot;
        static Color ColorOf(string hex) { ColorUtility.TryParseHtmlString("#" + hex, out var color); return color; }

        [MenuItem("Tools/Merchant/P3/Open or Create Interaction Sandbox")]
        public static void OpenOrCreate()
        {
            RequireIdle();
            if (File.Exists(ScenePath)) EditorSceneManager.OpenScene(ScenePath);
            else Build();
        }
        static void RequireIdle()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play Mode first.");
            for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
                if (UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).isDirty)
                    throw new InvalidOperationException("Unsaved scene; sandbox generation stopped.");
        }
        public static string Build()
        {
            RequireIdle();
            string[] ids = { "p3_key", "p3_charm", "p3_letter" };
            if (File.Exists(ScenePath)) throw new IOException("Sandbox scene already exists; open it instead.");
            foreach (var id in ids) if (File.Exists(DataRoot + "/" + id + ".asset")) throw new IOException("Sample definition already exists: " + id);
            EnsureFolder(DataRoot); EnsureFolder(Path.GetDirectoryName(ScenePath).Replace('\\', '/'));
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            cameraObject.tag = "MainCamera"; cameraObject.transform.position = new Vector3(0, 0, -10);
            var camera = cameraObject.GetComponent<Camera>(); camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = ColorOf("141D22");

            var canvasObject = new GameObject("P3 Item Workbench", typeof(Canvas), typeof(CanvasScaler));
            var canvas = canvasObject.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObject.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720); scaler.matchWidthOrHeight = .5f;
            canvasRoot = canvasObject.transform;
            Box("Background", canvasRoot, Vector2.zero, new Vector2(1280, 720), "141D22");
            TextAt("Title", canvasRoot, "MERCHANT  /  ITEM WORKBENCH", new Vector2(0, 306), new Vector2(1150, 42), 30, "F1DFB0");
            TextAt("Instructions", canvasRoot, "CLICK inspect  |  DRAG move / store / retrieve  |  ESC cancel", new Vector2(0, 261), new Vector2(1150, 30), 19, "A9BDC5");
            var workbench = canvasObject.AddComponent<ItemInteractionWorkbench>(); workbench.canvas = canvas;
            workbench.counterArea = Box("Counter Drop Area", canvasRoot, new Vector2(-215, -32), new Vector2(720, 390), "263C42");
            TextAt("Counter Label", canvasRoot, "COUNTER", new Vector2(-215, 137), new Vector2(660, 30), 23, "D8C99D");
            Box("Drawer Panel", canvasRoot, new Vector2(410, -32), new Vector2(335, 390), "263039");
            TextAt("Drawer Label", canvasRoot, "DRAWER  /  6 SLOTS", new Vector2(410, 137), new Vector2(310, 30), 21, "D8C99D");
            workbench.slots = new RectTransform[6];
            for (int i = 0; i < 6; i++) {
                var position = new Vector2(335 + i % 2 * 150, 54 - i / 2 * 113);
                workbench.slots[i] = Box("Drawer Slot " + (i + 1), canvasRoot, position, new Vector2(128, 96), "3D515B");
                TextAt("Slot Number " + i, canvasRoot, (i + 1).ToString(), position + new Vector2(-50, 34), new Vector2(22, 22), 13, "94ACB5");
            }
            workbench.status = TextAt("Status", canvasRoot, "Ready", new Vector2(0, -279), new Vector2(1160, 44), 20, "F1DFB0");
            workbench.eventLog = TextAt("Event", canvasRoot, "Last event: none", new Vector2(0, -321), new Vector2(1160, 30), 16, "8CBBAA");
            workbench.items = new ItemInteractionView[3];
            string[] titles = { "BRASS KEY", "GREEN CHARM", "SEALED LETTER" };
            string[] details = { "Practice key. Interaction data only; no unlock or pricing is connected.", "Practice charm. Store it, retrieve it, and try an occupied drawer.", "Practice letter. Inspecting it does not change item ownership." };
            string[] iconPaths = { "Assets/Merchant/Art/MerchantUI/icon_key.png", "Assets/Merchant/Art/MerchantUI/icon_star.png", "Assets/Merchant/Art/MerchantUI/paper_folded.png" };
            string[] colors = { "B9CED4", "78C9EA", "F1DEAC" };
            for (int i = 0; i < 3; i++) {
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(iconPaths[i]);
                if (!sprite) throw new InvalidOperationException("Sample artwork missing: " + iconPaths[i]);
                var definition = ScriptableObject.CreateInstance<ItemDefinition>();
                definition.id = ids[i]; definition.displayName = titles[i]; definition.icon = sprite; definition.baseValue = 0;
                AssetDatabase.CreateAsset(definition, DataRoot + "/" + ids[i] + ".asset");
                var rect = Box(titles[i], canvasRoot, new Vector2(-435 + i * 218, -36), new Vector2(116, 84), "4B6570");
                var view = rect.gameObject.AddComponent<ItemInteractionView>();
                var icon = Box("Icon", rect, new Vector2(0, 6), new Vector2(55, 49), colors[i]).GetComponent<Image>();
                icon.sprite = sprite; icon.preserveAspect = true; view.icon = icon;
                view.label = TextAt("Name", rect, titles[i], new Vector2(0, -29), new Vector2(110, 22), 12, "F6EDD7");
                view.Configure("sample_" + ids[i], ids[i], titles[i], details[i], sprite);
                var binding = rect.gameObject.AddComponent<LegacyItemBinding>(); binding.definition = definition;
                binding.itemState = new ItemState { instanceId = view.instanceId, definitionId = definition.id }; binding.description = details[i];
                workbench.items[i] = view;
            }

            var modal = Box("Inspection", canvasRoot, Vector2.zero, new Vector2(1280, 720), "10191E");
            workbench.inspectionPanel = modal.gameObject;
            workbench.inspectionTitle = TextAt("Inspection Title", modal, "Item", new Vector2(0, 242), new Vector2(1000, 50), 30, "F1DFB0");
            var preview = Box("Preview Image", modal, new Vector2(-250, -10), new Vector2(300, 290), "FFFFFF").GetComponent<Image>();
            preview.preserveAspect = true; workbench.inspectionImage = preview;
            workbench.inspectionDescription = TextAt("Description", modal, "", new Vector2(225, 0), new Vector2(480, 320), 21, "BCD0D4");
            workbench.inspectionClose = Box("Close Inspection", modal, new Vector2(0, -262), new Vector2(300, 56), "48615E");
            TextAt("Close Label", workbench.inspectionClose, "CLOSE  /  ESC", Vector2.zero, new Vector2(280, 50), 22, "F1DFB0");
            modal.gameObject.SetActive(false);
            if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new IOException("Failed to save new sandbox.");
            AssetDatabase.SaveAssets(); Selection.activeGameObject = canvasObject;
            return ScenePath;
        }
        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            var parent = Path.GetDirectoryName(path).Replace('\\', '/'); EnsureFolder(parent);
            if (string.IsNullOrEmpty(AssetDatabase.CreateFolder(parent, Path.GetFileName(path)))) throw new IOException("Cannot create folder: " + path);
        }
        static RectTransform Rect(string name, Transform parent, Vector2 position, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform)); var rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false); rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
            rect.anchoredPosition = position; rect.sizeDelta = size; return rect;
        }
        static RectTransform Box(string name, Transform parent, Vector2 position, Vector2 size, string color)
        { var rect = Rect(name, parent, position, size); var image = rect.gameObject.AddComponent<Image>(); image.color = ColorOf(color); image.raycastTarget = false; return rect; }
        static Text TextAt(string name, Transform parent, string value, Vector2 position, Vector2 size, int pointSize, string color)
        {
            var rect = Rect(name, parent, position, size); var text = rect.gameObject.AddComponent<Text>();
            text.font = font; text.text = value; text.fontSize = pointSize; text.color = ColorOf(color);
            text.alignment = TextAnchor.MiddleCenter; text.raycastTarget = false;
            return text;
        }
    }
}
