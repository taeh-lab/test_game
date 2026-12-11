using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Merchant.Features.DayCycle;
using Merchant.Features.GameFlow;
using Merchant.Features.Trading;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Merchant.Features.Appraisal.Editor
{
    public static class BuildAppraisalShop
    {
        public const string ScenePath="Assets/Merchant/Scenes/Integration/P6_AppraisalShop.unity";
        public const string DataRoot="Assets/Merchant/Data/Appraisal";
        public const string PrefabRoot="Assets/Merchant/Prefabs/Appraisal";
        static Font font;
        [MenuItem("Tools/Merchant/P6/Open or Create Appraisal Shop")]
        public static void OpenOrCreate(){RequireIdle();if(File.Exists(ScenePath))EditorSceneManager.OpenScene(ScenePath);else Build();}
        static void RequireIdle()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Exit Play Mode first");
            for(int i=0;i<UnityEngine.SceneManagement.SceneManager.sceneCount;i++)if(UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).isDirty)
                throw new InvalidOperationException("Save current changes first");
        }
        public static string Build()
        {
            RequireIdle();
            if(File.Exists(ScenePath)||AssetDatabase.IsValidFolder(DataRoot)||AssetDatabase.IsValidFolder(PrefabRoot))throw new IOException("P6 output already exists; refusing to overwrite");
            if(!AssetDatabase.CopyAsset("Assets/Merchant/Scenes/Integration/P5_PlayableShop.unity",ScenePath))throw new IOException("P5 playable scene missing");
            var scene=EditorSceneManager.OpenScene(ScenePath);
            var old=UnityEngine.Object.FindFirstObjectByType<PersistentShopWorkbench>();
            var oldMenus=UnityEngine.Object.FindFirstObjectByType<ShopMenus>();
            if(!old||!oldMenus||old.settings.ConfigurationError()!=null)throw new InvalidOperationException("P5 setup is invalid");
            Folder(DataRoot+"/Products");Folder(DataRoot+"/Customers");Folder(DataRoot+"/Scenarios");Folder(PrefabRoot);
            string fakeId=old.settings.dayTemplates[0].stock[0].product.definitionId;
            var products=new Dictionary<string,TradeProductDefinition>(StringComparer.Ordinal);
            var entries=new List<AppraisalEntry>();
            foreach(var source in old.settings.dayTemplates.SelectMany(d=>d.stock).Select(s=>s.product)){
                if(products.ContainsKey(source.definitionId))continue;
                bool fake=source.definitionId==fakeId;var p=UnityEngine.Object.Instantiate(source);
                p.salePrice=fake?5:source.salePrice;
                if(fake)p.description="An old brass key with a maker's stamp. Its material has not been verified.";
                string file=fake?"Key":("Product_"+products.Count.ToString("00"));
                AssetDatabase.CreateAsset(p,DataRoot+"/Products/"+file+".asset");products.Add(p.definitionId,p);
                entries.Add(new AppraisalEntry{definitionId=p.definitionId,counterfeit=fake,claimedValue=fake?45:source.salePrice,confirmedValue=p.salePrice,
                    finding=fake?"The maker's stamp is shallow. Worn edges reveal cheap alloy.":"The maker's mark and material are consistent under the lens."});
            }
            var customers=new Dictionary<CustomerDefinition,CustomerDefinition>();
            foreach(var source in old.settings.dayTemplates.SelectMany(d=>d.visits).Select(v=>v.customer).Distinct()){
                var c=UnityEngine.Object.Instantiate(source);
                if(c.acceptedProduct)c.acceptedProduct=products[c.acceptedProduct.definitionId];
                AssetDatabase.CreateAsset(c,DataRoot+"/Customers/Customer_"+customers.Count.ToString("00")+".asset");customers.Add(source,c);
            }
            var scenarios=new TradeScenario[old.settings.dayTemplates.Length];
            for(int i=0;i<scenarios.Length;i++){
                var source=old.settings.dayTemplates[i];var s=ScriptableObject.CreateInstance<TradeScenario>();s.startingGold=source.startingGold;
                s.stock=source.stock.Select(e=>new TradeStockEntry{instanceId=e.instanceId,product=products[e.product.definitionId]}).ToArray();
                s.visits=source.visits.Select(v=>new CustomerVisit{customer=customers[v.customer],offeredInstanceId=v.offeredInstanceId}).ToArray();
                AssetDatabase.CreateAsset(s,DataRoot+"/Scenarios/Day_"+i.ToString("00")+".asset");scenarios[i]=s;
            }
            var run=UnityEngine.Object.Instantiate(old.settings);run.dayTemplates=scenarios;AssetDatabase.CreateAsset(run,DataRoot+"/GameRun.asset");
            var progression=UnityEngine.Object.Instantiate(oldMenus.progression);AssetDatabase.CreateAsset(progression,DataRoot+"/Progression.asset");
            var tool=ScriptableObject.CreateInstance<AppraisalToolDefinition>();AssetDatabase.CreateAsset(tool,DataRoot+"/MagnifyingLens.asset");
            var catalog=ScriptableObject.CreateInstance<AppraisalCatalog>();catalog.tool=tool;catalog.entries=entries.ToArray();
            string error=catalog.ConfigurationError(run);if(error!=null)throw new InvalidOperationException(error);
            AssetDatabase.CreateAsset(catalog,DataRoot+"/AppraisalCatalog.asset");

            old.enabled=false;PrefabUtility.RecordPrefabInstancePropertyModifications(old);
            var b=old.gameObject.AddComponent<AppraisalWorkbench>();CopyPublicFields(old,b);b.settings=run;
            font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var buttonRect=Box("Use Appraisal Tool",b.layout.inspectionPanel.transform,new Vector2(350,-300),new Vector2(650,62),new Color(.36f,.49f,.39f));
            b.appraiseButton=buttonRect.gameObject.AddComponent<Button>();b.appraiseButton.targetGraphic=buttonRect.GetComponent<Image>();
            TextAt("Label",buttonRect,"USE MAGNIFYING LENS",Vector2.zero,new Vector2(620,58),23);
            b.appraisalHint=TextAt("Appraisal hint",b.layout.inspectionPanel.transform,"Use the lens to verify the mark.",new Vector2(-450,-310),new Vector2(650,80),20);
            var help=b.layout.transform.Find("Help text");if(help)help.GetComponent<Text>().text="CLICK: inspect\nLENS: appraise\nDRAG: owned goods\nESC: close / menu";
            var presenter=b.layout.customerPresenter;b.layout.customerPresenter=null;
            PrefabUtility.SaveAsPrefabAssetAndConnect(b.gameObject,PrefabRoot+"/AppraisalPanel.prefab",InteractionMode.AutomatedAction);
            b.layout.customerPresenter=presenter;PrefabUtility.RecordPrefabInstancePropertyModifications(b.layout);

            oldMenus.enabled=false;PrefabUtility.RecordPrefabInstancePropertyModifications(oldMenus);
            var m=oldMenus.gameObject.AddComponent<AppraisalMenus>();CopyPublicFields(oldMenus,m);m.progression=progression;m.catalog=catalog;
            var restart=m.resultNew;var title=m.resultTitle;
            oldMenus.workbench=null;oldMenus.resultNew=null;oldMenus.resultTitle=null;
            m.workbench=null;m.resultNew=null;m.resultTitle=null;
            PrefabUtility.SaveAsPrefabAssetAndConnect(m.gameObject,PrefabRoot+"/Menus.prefab",InteractionMode.AutomatedAction);
            m.workbench=b;m.resultNew=restart;m.resultTitle=title;PrefabUtility.RecordPrefabInstancePropertyModifications(m);
            b.layout.canvas.enabled=false;PrefabUtility.RecordPrefabInstancePropertyModifications(b.layout.canvas);
            EditorSceneManager.MarkSceneDirty(scene);if(!EditorSceneManager.SaveScene(scene))throw new IOException("Could not save P6 scene");
            Selection.activeObject=catalog;return ScenePath;
        }
        // Only public Inspector fields are copied; runtime model/private state is never accessed.
        static void CopyPublicFields(Component source,Component target)
        {
            foreach(var field in source.GetType().GetFields(BindingFlags.Public|BindingFlags.Instance)){
                var other=target.GetType().GetField(field.Name,BindingFlags.Public|BindingFlags.Instance);
                if(other!=null&&other.FieldType==field.FieldType)other.SetValue(target,field.GetValue(source));
            }
        }
        static void Folder(string path){if(AssetDatabase.IsValidFolder(path))return;var p=Path.GetDirectoryName(path).Replace('\\','/');Folder(p);if(string.IsNullOrEmpty(AssetDatabase.CreateFolder(p,Path.GetFileName(path))))throw new IOException(path);}
        static RectTransform Box(string name,Transform parent,Vector2 pos,Vector2 size,Color color)
        {
            var g=new GameObject(name,typeof(RectTransform),typeof(Image));var r=(RectTransform)g.transform;r.SetParent(parent,false);
            r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);r.anchoredPosition=pos;r.sizeDelta=size;
            var image=g.GetComponent<Image>();image.color=color;image.raycastTarget=true;return r;
        }
        static Text TextAt(string name,Transform parent,string value,Vector2 pos,Vector2 size,int fontSize)
        {
            var g=new GameObject(name,typeof(RectTransform),typeof(Text));var r=(RectTransform)g.transform;r.SetParent(parent,false);
            r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);r.anchoredPosition=pos;r.sizeDelta=size;
            var t=g.GetComponent<Text>();t.font=font;t.text=value;t.fontSize=fontSize;t.color=new Color(.94f,.88f,.73f);t.alignment=TextAnchor.MiddleCenter;t.raycastTarget=false;return t;
        }
    }
}
