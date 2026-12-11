using System;
using System.IO;
using LastForge.P2;
using Merchant.Features.ItemInteraction;
using Merchant.Rules;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Merchant.Features.Trading.Editor
{
    public static class BuildTradingIntegration
    {
        public const string ScenePath = "Assets/Merchant/Scenes/Integration/P4_ShopTrading.unity";
        const string Source = "Assets/Merchant/Scenes/Atmosphere/P2_Atmosphere.unity";
        static Font font;
        static Color C(string hex) { ColorUtility.TryParseHtmlString("#" + hex, out var c); return c; }

        [MenuItem("Tools/Merchant/P4/Open or Create Integrated Shop")]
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
            RequireIdle(); if (File.Exists(ScenePath)) throw new IOException("Integration scene already exists");
            var definitions = new ItemDefinition[3];
            string[] ids = { "p3_key", "p3_charm", "p3_letter" };
            for (int i = 0; i < 3; i++) {
                definitions[i] = AssetDatabase.LoadAssetAtPath<ItemDefinition>("Assets/Merchant/Data/ItemInteraction/" + ids[i] + ".asset");
                if (!definitions[i] || !definitions[i].icon) throw new InvalidOperationException("Missing P3 sample: " + ids[i]);
            }
            if (!AssetDatabase.IsValidFolder("Assets/Merchant/Scenes/Integration")) AssetDatabase.CreateFolder("Assets/Merchant/Scenes", "Integration");
            if (!AssetDatabase.CopyAsset(Source, ScenePath)) throw new IOException("Cannot copy P2 scene");
            var scene = EditorSceneManager.OpenScene(ScenePath);
            var atmosphere = UnityEngine.Object.FindFirstObjectByType<P2Atmosphere>();
            if (!atmosphere) throw new InvalidOperationException("P2 atmosphere missing");
            var oldCanvas = GameObject.Find("Shop Canvas"); if (oldCanvas) oldCanvas.SetActive(false);
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var ui = new GameObject("P4 Integrated Trading", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(TradeWorkbench));
            var canvas = ui.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 20;
            var scaler = ui.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = .5f;
            var root = ui.transform; var bench = ui.GetComponent<TradeWorkbench>(); bench.canvas = canvas;
            Box("Header", root, new Vector2(0, 495), new Vector2(1920, 90), "202A27");
            TextAt("Title", root, "THE LAST MERCHANT / INTEGRATED SHOP", new Vector2(-350, 505), new Vector2(1100, 45), 27);
            bench.goldLabel = TextAt("Gold", root, "GOLD 100 G", new Vector2(740, 505), new Vector2(370, 45), 28);
            TextAt("Phase", root, "P1 / P2 / P3 / TRADE", new Vector2(0, 465), new Vector2(500, 25), 14);
            atmosphere.headline = TextAt("Weather", root, "", new Vector2(-590, 465), new Vector2(650, 25), 15);
            atmosphere.detail = TextAt("Atmosphere detail", root, "", new Vector2(620, 465), new Vector2(650, 25), 14);
            atmosphere.rainButton = ButtonAt("RAIN", root, new Vector2(-800, 411), new Vector2(135, 40));
            atmosphere.snowButton = ButtonAt("SNOW", root, new Vector2(-650, 411), new Vector2(135, 40));
            atmosphere.fogButton = ButtonAt("FOG", root, new Vector2(-500, 411), new Vector2(135, 40));
            atmosphere.nightButton = ButtonAt("NIGHT", root, new Vector2(-350, 411), new Vector2(135, 40));
            atmosphere.walkersButton = ButtonAt("WALKERS", root, new Vector2(-200, 411), new Vector2(135, 40));
            atmosphere.soundButton = ButtonAt("SOUND", root, new Vector2(-50, 411), new Vector2(135, 40));
            Box("Customer info", root, new Vector2(625, 160), new Vector2(560, 180), "263530");
            bench.visitorLabel = TextAt("Visitor", root, "NO CUSTOMER", new Vector2(625, 208), new Vector2(530, 38), 23);
            bench.offerLabel = TextAt("Offer", root, "", new Vector2(625, 137), new Vector2(520, 100), 20);
            Box("Help", root, new Vector2(-740, 90), new Vector2(360, 210), "263530");
            TextAt("Help text", root, "CLICK: inspect / select\nDRAG: owned items only\nESC: close / cancel\nRetrieve before selling", new Vector2(-740, 90), new Vector2(340, 190), 20);

            Box("Trade table", root, new Vector2(0, -335), new Vector2(1920, 410), "292C29");
            bench.offerArea = Box("Visitor offer", root, new Vector2(-790, -315), new Vector2(250, 250), "3B3530");
            TextAt("Offer title", root, "VISITOR GOODS", new Vector2(-790, -170), new Vector2(270, 32), 20);
            bench.counterArea = Box("Owned counter", root, new Vector2(-270, -315), new Vector2(720, 250), "4C4736");
            TextAt("Counter title", root, "YOUR COUNTER", new Vector2(-270, -170), new Vector2(700, 32), 20);
            Box("Drawer", root, new Vector2(350, -315), new Vector2(350, 280), "303E39");
            TextAt("Drawer title", root, "DRAWER / 6 SLOTS", new Vector2(350, -155), new Vector2(350, 32), 20);
            bench.slots = new RectTransform[6];
            for (int i = 0; i < 6; i++) {
                var p = new Vector2(265 + i % 2 * 170, -220 - i / 2 * 93);
                bench.slots[i] = Box("Slot " + (i + 1), root, p, new Vector2(145, 78), "52605A");
                TextAt("Slot number", bench.slots[i], (i + 1).ToString(), new Vector2(-62, 26), new Vector2(18, 20), 11);
            }
            bench.nextButton = ButtonAt("NEXT CUSTOMER", root, new Vector2(750, -200), new Vector2(350, 48));
            bench.buyButton = ButtonAt("BUY / PAY", root, new Vector2(750, -260), new Vector2(350, 48));
            bench.sellButton = ButtonAt("SELL SELECTED", root, new Vector2(750, -320), new Vector2(350, 48));
            bench.rejectButton = ButtonAt("REJECT / SEND AWAY", root, new Vector2(750, -380), new Vector2(350, 48));
            bench.selectedLabel = TextAt("Selected", root, "", new Vector2(-270, -463), new Vector2(1150, 30), 16);
            bench.statusLabel = TextAt("Status", root, "", new Vector2(0, -498), new Vector2(1850, 30), 18);
            bench.eventLabel = TextAt("Last event", root, "Last event: none", new Vector2(0, -529), new Vector2(1800, 22), 13);

            bench.items = new ItemInteractionView[3]; bench.catalog = new TradeSample[3];
            int[] buys = { 30, 40, 20 }, sells = { 45, 60, 35 };
            for (int i = 0; i < 3; i++) {
                var definition = definitions[i];
                var rect = Box(definition.displayName, root, new Vector2(-480 + i * 210, -320), new Vector2(130, 74), "67796B");
                var view = rect.gameObject.AddComponent<ItemInteractionView>();
                view.icon = Box("Icon", rect, new Vector2(0, 13), new Vector2(45, 38), "FFFFFF").GetComponent<Image>();
                view.icon.preserveAspect = true;
                view.label = TextAt("Name", rect, "", new Vector2(0, -22), new Vector2(126, 28), 11);
                string instance = "trade_" + definition.id;
                string description = "Sample " + definition.displayName + ". Fixed test prices; no hidden appraisal or save data.";
                view.Configure(instance, definition.id, definition.displayName, description, definition.icon);
                var binding = rect.gameObject.AddComponent<LegacyItemBinding>(); binding.definition = definition;
                binding.itemState = new ItemState { instanceId = instance, definitionId = definition.id }; binding.description = description;
                bench.items[i] = view;
                bench.catalog[i] = new TradeSample { instanceId = instance, definitionId = definition.id, purchasePrice = buys[i], salePrice = sells[i] };
            }
            var modal = Box("Inspection", root, Vector2.zero, new Vector2(1920, 1080), "17221D");
            modal.GetComponent<Image>().raycastTarget = true;
            bench.inspectionPanel = modal.gameObject;
            bench.inspectionTitle = TextAt("Title", modal, "", new Vector2(0, 350), new Vector2(1600, 70), 36);
            bench.inspectionImage = Box("Preview", modal, new Vector2(-450, 0), new Vector2(450, 460), "FFFFFF").GetComponent<Image>();
            bench.inspectionImage.preserveAspect = true;
            bench.inspectionDescription = TextAt("Description", modal, "", new Vector2(320, 0), new Vector2(800, 450), 26);
            bench.inspectionClose = Box("Close inspection", modal, new Vector2(0, -390), new Vector2(400, 70), "4D6957");
            TextAt("Close", bench.inspectionClose, "CLOSE / ESC", Vector2.zero, new Vector2(380, 65), 28); modal.gameObject.SetActive(false);
            BuildCustomer(bench);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Cannot save integration scene");
            Selection.activeGameObject = ui; return ScenePath;
        }
        static void BuildCustomer(TradeWorkbench bench)
        {
            var anchor = GameObject.Find("CustomerAnchor"); if (!anchor) throw new InvalidOperationException("P1 customer anchor missing");
            var go = new GameObject("Trading Customer (placeholder)"); go.transform.SetParent(anchor.transform, false);
            var square = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Merchant/Art/Shop/Square.asset");
            var disc = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Merchant/Art/Shop/Disc.asset");
            bench.customerVisual = go;
            bench.customerCoat = Part("Coat", go.transform, square, new Vector2(0, .5f), new Vector2(1.25f, 1.8f), "57755E", 1);
            Part("Head", go.transform, disc, new Vector2(0, 1.85f), new Vector2(.75f, .85f), "C9AE85", 2);
            Part("Hat", go.transform, square, new Vector2(0, 2.22f), new Vector2(1.1f, .18f), "3A352E", 3);
            Part("Left eye", go.transform, disc, new Vector2(-.16f, 1.94f), new Vector2(.06f, .08f), "302D28", 4);
            Part("Right eye", go.transform, disc, new Vector2(.16f, 1.94f), new Vector2(.06f, .08f), "302D28", 4);
            go.SetActive(false);
        }
        static SpriteRenderer Part(string name, Transform parent, Sprite sprite, Vector2 pos, Vector2 size, string color, int order)
        {
            var go = new GameObject(name, typeof(SpriteRenderer)); go.transform.SetParent(parent, false); go.transform.localPosition = pos;
            var r = go.GetComponent<SpriteRenderer>(); r.sprite = sprite; r.drawMode = SpriteDrawMode.Sliced; r.size = size; r.color = C(color);
            r.sortingLayerName = "Customer"; r.sortingOrder = order; return r;
        }
        static RectTransform Box(string name, Transform parent, Vector2 pos, Vector2 size, string color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image)); var r = (RectTransform)go.transform;
            r.SetParent(parent, false); r.anchorMin = r.anchorMax = r.pivot = new Vector2(.5f,.5f); r.anchoredPosition = pos; r.sizeDelta = size;
            var image = go.GetComponent<Image>(); image.color = C(color); image.raycastTarget = false; return r;
        }
        static Text TextAt(string name, Transform parent, string value, Vector2 pos, Vector2 size, int fontSize)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text)); var r = (RectTransform)go.transform;
            r.SetParent(parent, false); r.anchorMin = r.anchorMax = r.pivot = new Vector2(.5f,.5f); r.anchoredPosition = pos; r.sizeDelta = size;
            var text = go.GetComponent<Text>(); text.font = font; text.text = value; text.fontSize = fontSize;
            text.alignment = TextAnchor.MiddleCenter; text.color = C("F0E4C5"); text.raycastTarget = false; return text;
        }
        static Button ButtonAt(string name, Transform parent, Vector2 pos, Vector2 size)
        {
            var r = Box(name, parent, pos, size, "57705C"); var image = r.GetComponent<Image>(); image.raycastTarget = true;
            var b = r.gameObject.AddComponent<Button>(); b.targetGraphic = image;
            var colors = b.colors; colors.disabledColor = new Color(.38f,.38f,.38f,.7f); b.colors = colors;
            TextAt("Label", r, name, Vector2.zero, size - new Vector2(8, 4), 18); return b;
        }
    }
}
