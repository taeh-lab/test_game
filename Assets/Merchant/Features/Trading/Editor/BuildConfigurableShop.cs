using System;
using System.IO;
using Merchant.Features.ItemInteraction;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Merchant.Features.Trading.Editor
{
    public static class BuildConfigurableShop
    {
        public const string ScenePath = "Assets/Merchant/Scenes/Integration/P4_ConfigurableShop.unity";
        public const string DataRoot = "Assets/Merchant/Data/Trading";
        public const string PrefabRoot = "Assets/Merchant/Prefabs/Trading";
        public const string ScenarioPath = DataRoot + "/DefaultScenario.asset";
        public const string PanelPath = PrefabRoot + "/TradingPanel.prefab";
        public const string ItemPath = PrefabRoot + "/TradeItem.prefab";
        public const string CustomerPath = PrefabRoot + "/Customer.prefab";

        [MenuItem("Tools/Merchant/P4/Open or Create Configurable Shop")]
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
            string[] productNames = { "Key", "Charm", "Letter" };
            foreach (var path in new[] { ScenePath, ScenarioPath, PanelPath, ItemPath, CustomerPath,
                DataRoot + "/Customers/Seller.asset", DataRoot + "/Customers/Buyer.asset",
                DataRoot + "/Products/Key.asset", DataRoot + "/Products/Charm.asset", DataRoot + "/Products/Letter.asset" })
                if (File.Exists(path)) throw new IOException("Refusing to overwrite: " + path);
            if (!File.Exists(BuildTradingIntegration.ScenePath)) throw new FileNotFoundException("Original P4 scene is required");
            Folder(DataRoot + "/Products"); Folder(DataRoot + "/Customers"); Folder(PrefabRoot);
            if (!AssetDatabase.CopyAsset(BuildTradingIntegration.ScenePath, ScenePath)) throw new IOException("Cannot copy P4 scene");
            var scene = EditorSceneManager.OpenScene(ScenePath);
            var bench = UnityEngine.Object.FindFirstObjectByType<TradeWorkbench>();
            if (!bench || bench.items.Length != 3 || !bench.customerVisual || bench.scenario) throw new InvalidOperationException("Expected original P4 wiring");

            var itemClone = UnityEngine.Object.Instantiate(bench.items[0].gameObject); itemClone.name = "TradeItem";
            var oldBinding = itemClone.GetComponent<LegacyItemBinding>(); if (oldBinding) UnityEngine.Object.DestroyImmediate(oldBinding);
            var itemView = itemClone.GetComponent<ItemInteractionView>();
            itemView.Rect.anchoredPosition = Vector2.zero; itemView.Rect.localScale = Vector3.one;
            itemView.Configure("", "", "PRODUCT", "", itemView.icon.sprite);
            var itemPrefab = PrefabUtility.SaveAsPrefabAsset(itemClone, ItemPath).GetComponent<ItemInteractionView>();
            UnityEngine.Object.DestroyImmediate(itemClone);

            var customerClone = UnityEngine.Object.Instantiate(bench.customerVisual); customerClone.name = "Customer";
            customerClone.transform.position = Vector3.zero; customerClone.transform.rotation = Quaternion.identity;
            var appearance = customerClone.AddComponent<CustomerAppearance>();
            appearance.coat = customerClone.transform.Find("Coat").GetComponent<SpriteRenderer>();
            customerClone.SetActive(true);
            var customerPrefab = PrefabUtility.SaveAsPrefabAsset(customerClone, CustomerPath);
            UnityEngine.Object.DestroyImmediate(customerClone);

            var products = new TradeProductDefinition[3];
            for (int i = 0; i < 3; i++) {
                var view = bench.items[i]; var oldPrice = bench.catalog[i];
                var product = ScriptableObject.CreateInstance<TradeProductDefinition>();
                product.definitionId = view.definitionId; product.displayName = view.displayName;
                product.description = view.description; product.icon = view.icon.sprite;
                product.purchasePrice = oldPrice.purchasePrice; product.salePrice = oldPrice.salePrice;
                AssetDatabase.CreateAsset(product, DataRoot + "/Products/" + productNames[i] + ".asset"); products[i] = product;
            }
            var seller = Customer("seller", "SELLER", VisitKind.Seller, customerPrefab, new Color(.38f,.52f,.40f));
            AssetDatabase.CreateAsset(seller, DataRoot + "/Customers/Seller.asset");
            var buyer = Customer("buyer", "BUYER", VisitKind.Buyer, customerPrefab, new Color(.47f,.38f,.62f));
            AssetDatabase.CreateAsset(buyer, DataRoot + "/Customers/Buyer.asset");
            var scenario = ScriptableObject.CreateInstance<TradeScenario>(); scenario.startingGold = bench.startingGold;
            scenario.stock = new TradeStockEntry[3]; scenario.visits = new CustomerVisit[6];
            for (int i = 0; i < 3; i++) {
                var id = bench.catalog[i].instanceId;
                scenario.stock[i] = new TradeStockEntry { instanceId = id, product = products[i] };
                scenario.visits[i * 2] = new CustomerVisit { customer = seller, offeredInstanceId = id };
                scenario.visits[i * 2 + 1] = new CustomerVisit { customer = buyer, offeredInstanceId = "" };
            }
            var error = scenario.ConfigurationError(); if (error != null) throw new InvalidOperationException(error);
            AssetDatabase.CreateAsset(scenario, ScenarioPath);

            var anchor = bench.customerVisual.transform.parent;
            UnityEngine.Object.DestroyImmediate(bench.customerVisual); bench.customerVisual = null; bench.customerCoat = null;
            var presenter = anchor.gameObject.AddComponent<CustomerPresenter>(); presenter.anchor = anchor;
            foreach (var item in bench.items) UnityEngine.Object.DestroyImmediate(item.gameObject);
            bench.items = Array.Empty<ItemInteractionView>(); bench.catalog = Array.Empty<TradeSample>();
            bench.scenario = scenario; bench.itemPrefab = itemPrefab; bench.customerPresenter = null;
            bench.name = "Configurable Trading Panel";
            var relay = bench.gameObject.AddComponent<TradeEventRelay>(); relay.source = bench;
            PrefabUtility.SaveAsPrefabAssetAndConnect(bench.gameObject, PanelPath, InteractionMode.AutomatedAction);
            bench.customerPresenter = presenter; PrefabUtility.RecordPrefabInstancePropertyModifications(bench);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Cannot save configurable shop");
            Selection.activeObject = scenario;
            return ScenePath;
        }
        static CustomerDefinition Customer(string id, string title, VisitKind role, GameObject prefab, Color tint)
        {
            var c = ScriptableObject.CreateInstance<CustomerDefinition>(); c.customerId = id; c.displayName = title;
            c.role = role; c.visualPrefab = prefab; c.coatTint = tint; return c;
        }
        static void Folder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            var parent = Path.GetDirectoryName(path).Replace('\\','/'); Folder(parent);
            if (string.IsNullOrEmpty(AssetDatabase.CreateFolder(parent, Path.GetFileName(path)))) throw new IOException("Cannot create " + path);
        }
    }
}
