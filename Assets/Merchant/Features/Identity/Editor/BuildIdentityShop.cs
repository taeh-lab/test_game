using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Merchant.Features.Appraisal;
using Merchant.Features.DayCycle;
using Merchant.Features.Trading;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Merchant.Features.Identity.Editor
{
    public static class BuildIdentityShop
    {
        public const string ScenePath="Assets/Merchant/Scenes/Integration/P6_IdentityShop.unity";
        public const string DataRoot="Assets/Merchant/Data/Identity";
        public const string PrefabRoot="Assets/Merchant/Prefabs/Identity";
        static Font font;static Sprite square,disc;
        [MenuItem("Tools/Merchant/P6/Open or Create Identity Shop")]
        public static void OpenOrCreate(){RequireIdle();if(File.Exists(ScenePath))EditorSceneManager.OpenScene(ScenePath);else Build();}
        static void RequireIdle()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Exit Play Mode first");
            for(int i=0;i<UnityEngine.SceneManagement.SceneManager.sceneCount;i++)if(UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).isDirty)
                throw new InvalidOperationException("Save current scene changes first");
        }
        public static string Build()
        {
            RequireIdle();
            if(File.Exists(ScenePath)||AssetDatabase.IsValidFolder(DataRoot)||AssetDatabase.IsValidFolder(PrefabRoot))throw new IOException("Identity output already exists; refusing to overwrite");
            if(!AssetDatabase.CopyAsset("Assets/Merchant/Scenes/Integration/P6_AppraisalShop.unity",ScenePath))throw new IOException("Appraisal scene missing");
            var scene=EditorSceneManager.OpenScene(ScenePath);
            var old=UnityEngine.Object.FindFirstObjectByType<AppraisalWorkbench>();var oldMenus=UnityEngine.Object.FindFirstObjectByType<AppraisalMenus>();
            if(!old||!oldMenus||oldMenus.catalog.ConfigurationError(old.settings)!=null)throw new InvalidOperationException("Invalid appraisal setup");
            Folder(DataRoot+"/Products");Folder(DataRoot+"/Customers");Folder(DataRoot+"/Visitors");Folder(DataRoot+"/Scenarios");Folder(PrefabRoot);
            font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            square=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Merchant/Art/Shop/Square.asset");disc=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Merchant/Art/Shop/Disc.asset");
            var products=new Dictionary<string,TradeProductDefinition>(StringComparer.Ordinal);
            foreach(var source in old.settings.dayTemplates.SelectMany(d=>d.stock).Select(s=>s.product))if(!products.ContainsKey(source.definitionId)){
                var p=UnityEngine.Object.Instantiate(source);AssetDatabase.CreateAsset(p,DataRoot+"/Products/Product_"+products.Count.ToString("00")+".asset");products.Add(p.definitionId,p);
            }
            var customers=new Dictionary<CustomerDefinition,CustomerDefinition>();var profiles=new List<VisitorIdentityDefinition>();
            foreach(var source in old.settings.dayTemplates.SelectMany(d=>d.visits).Select(v=>v.customer).Distinct()){
                var c=UnityEngine.Object.Instantiate(source);if(c.acceptedProduct)c.acceptedProduct=products[c.acceptedProduct.definitionId];
                AssetDatabase.CreateAsset(c,DataRoot+"/Customers/Customer_"+customers.Count.ToString("00")+".asset");customers.Add(source,c);
                var p=ScriptableObject.CreateInstance<VisitorIdentityDefinition>();p.customerId=c.customerId;p.declaredName=c.displayName;
                p.observedFeature="No scar around either eye. The face differs from the wanted notice.";
                AssetDatabase.CreateAsset(p,DataRoot+"/Visitors/Visitor_"+profiles.Count.ToString("00")+".asset");profiles.Add(p);
            }
            var originalFirst=old.settings.dayTemplates[0].visits[0].customer;
            var suspect=UnityEngine.Object.Instantiate(originalFirst);
            var ids=new HashSet<string>(customers.Values.Select(c=>c.customerId),StringComparer.Ordinal);string suspectId="suspect_left_eye";while(ids.Contains(suspectId))suspectId+="_1";
            suspect.customerId=suspectId;suspect.displayName="ELIAS";if(suspect.acceptedProduct)suspect.acceptedProduct=products[suspect.acceptedProduct.definitionId];
            suspect.visualPrefab=SuspectPrefab(originalFirst.visualPrefab);
            AssetDatabase.CreateAsset(suspect,DataRoot+"/Customers/Suspect.asset");
            var notice=ScriptableObject.CreateInstance<WantedNoticeDefinition>();AssetDatabase.CreateAsset(notice,DataRoot+"/WantedNotice.asset");
            var suspectProfile=ScriptableObject.CreateInstance<VisitorIdentityDefinition>();suspectProfile.customerId=suspectId;suspectProfile.declaredName=suspect.displayName;
            suspectProfile.leftEyeScar=true;suspectProfile.wantedNoticeId=notice.noticeId;suspectProfile.observedFeature="A diagonal scar crosses the LEFT eye (viewer-left).";
            AssetDatabase.CreateAsset(suspectProfile,DataRoot+"/Visitors/Suspect.asset");profiles.Add(suspectProfile);
            var scenarios=new TradeScenario[old.settings.dayTemplates.Length];
            for(int i=0;i<scenarios.Length;i++){
                var source=old.settings.dayTemplates[i];var day=ScriptableObject.CreateInstance<TradeScenario>();day.startingGold=source.startingGold;
                day.stock=source.stock.Select(e=>new TradeStockEntry{instanceId=e.instanceId,product=products[e.product.definitionId]}).ToArray();
                day.visits=source.visits.Select((v,j)=>new CustomerVisit{customer=i==0&&j==0?suspect:customers[v.customer],offeredInstanceId=v.offeredInstanceId}).ToArray();
                AssetDatabase.CreateAsset(day,DataRoot+"/Scenarios/Day_"+i.ToString("00")+".asset");scenarios[i]=day;
            }
            var run=UnityEngine.Object.Instantiate(old.settings);run.dayTemplates=scenarios;AssetDatabase.CreateAsset(run,DataRoot+"/GameRun.asset");
            var progression=UnityEngine.Object.Instantiate(oldMenus.progression);AssetDatabase.CreateAsset(progression,DataRoot+"/Progression.asset");
            var tool=UnityEngine.Object.Instantiate(oldMenus.catalog.tool);AssetDatabase.CreateAsset(tool,DataRoot+"/MagnifyingLens.asset");
            var appraisal=UnityEngine.Object.Instantiate(oldMenus.catalog);appraisal.tool=tool;AssetDatabase.CreateAsset(appraisal,DataRoot+"/AppraisalCatalog.asset");
            var catalog=ScriptableObject.CreateInstance<IdentityCatalog>();catalog.notice=notice;catalog.visitors=profiles.ToArray();
            var error=catalog.ConfigurationError(run)??appraisal.ConfigurationError(run);if(error!=null)throw new InvalidOperationException(error);
            AssetDatabase.CreateAsset(catalog,DataRoot+"/IdentityCatalog.asset");

            old.enabled=false;PrefabUtility.RecordPrefabInstancePropertyModifications(old);
            var b=old.gameObject.AddComponent<IdentityWorkbench>();CopyPublicFields(old,b);b.settings=run;
            var review=b.gameObject.AddComponent<IdentityReviewPanel>();b.identityPanel=review;ReviewUI(b,review);
            var presenter=b.layout.customerPresenter;b.layout.customerPresenter=null;
            PrefabUtility.SaveAsPrefabAssetAndConnect(b.gameObject,PrefabRoot+"/IdentityPanel.prefab",InteractionMode.AutomatedAction);
            b.layout.customerPresenter=presenter;PrefabUtility.RecordPrefabInstancePropertyModifications(b.layout);
            oldMenus.enabled=false;PrefabUtility.RecordPrefabInstancePropertyModifications(oldMenus);
            var m=oldMenus.gameObject.AddComponent<IdentityMenus>();CopyPublicFields(oldMenus,m);m.progression=progression;m.catalog=appraisal;m.identityCatalog=catalog;
            var restart=m.resultNew;var title=m.resultTitle;oldMenus.workbench=null;oldMenus.resultNew=null;oldMenus.resultTitle=null;
            m.workbench=null;m.resultNew=null;m.resultTitle=null;
            PrefabUtility.SaveAsPrefabAssetAndConnect(m.gameObject,PrefabRoot+"/Menus.prefab",InteractionMode.AutomatedAction);
            m.workbench=b;m.resultNew=restart;m.resultTitle=title;PrefabUtility.RecordPrefabInstancePropertyModifications(m);
            b.layout.canvas.enabled=false;PrefabUtility.RecordPrefabInstancePropertyModifications(b.layout.canvas);
            EditorSceneManager.MarkSceneDirty(scene);if(!EditorSceneManager.SaveScene(scene))throw new IOException("Cannot save identity shop");
            Selection.activeObject=catalog;return ScenePath;
        }
        static GameObject SuspectPrefab(GameObject source)
        {
            var go=UnityEngine.Object.Instantiate(source);go.name="Disguised Visitor";go.transform.position=Vector3.zero;go.transform.rotation=Quaternion.identity;
            var eye=go.transform.Find("Left eye");if(!eye)throw new InvalidOperationException("Customer left-eye anchor missing");
            var mark=new GameObject("Left Eye Scar",typeof(SpriteRenderer));mark.transform.SetParent(go.transform,false);mark.transform.localPosition=eye.localPosition;
            mark.transform.localRotation=Quaternion.Euler(0,0,-12);var r=mark.GetComponent<SpriteRenderer>();r.sprite=square;r.drawMode=SpriteDrawMode.Sliced;r.size=new Vector2(.055f,.30f);
            r.color=new Color(.65f,.16f,.13f);r.sortingLayerName="Customer";r.sortingOrder=eye.GetComponent<SpriteRenderer>().sortingOrder+1;
            go.AddComponent<VisitorIdentityAppearance>().leftEyeScar=mark;go.SetActive(true);
            var prefab=PrefabUtility.SaveAsPrefabAsset(go,PrefabRoot+"/SuspectCustomer.prefab");UnityEngine.Object.DestroyImmediate(go);return prefab;
        }
        static void ReviewUI(IdentityWorkbench b,IdentityReviewPanel p)
        {
            var root=b.transform;
            p.openPosterButton=Button("WANTED POSTER",root,new Vector2(540,410),new Vector2(250,45));
            p.reviewPanel=Box("Identity Review",root,Vector2.zero,new Vector2(1920,1080),new Color(.08f,.13f,.11f,.94f)).gameObject;
            TextAt("Heading",p.reviewPanel.transform,"CHECK THE VISITOR",new Vector2(0,410),new Vector2(1700,80),40);
            p.visitorPortrait=Portrait("Visitor Portrait",p.reviewPanel.transform,new Vector2(-430,60),true);
            p.declaredName=TextAt("Declared name",p.reviewPanel.transform,"CLAIMED NAME",new Vector2(350,230),new Vector2(850,65),30);
            p.observation=TextAt("Observation",p.reviewPanel.transform,"Examine the visitor.",new Vector2(350,100),new Vector2(850,170),25);
            p.comparisonHint=TextAt("Hint",p.reviewPanel.transform,"Compare the notice.",new Vector2(350,-50),new Vector2(850,100),21);
            p.reviewPosterButton=Button("VIEW WANTED POSTER",p.reviewPanel.transform,new Vector2(-430,-180),new Vector2(580,58));
            p.examineButton=Button("EXAMINE VISITOR",p.reviewPanel.transform,new Vector2(350,-180),new Vector2(580,58));
            p.admitButton=Button("ALLOW TRADE",p.reviewPanel.transform,new Vector2(-300,-350),new Vector2(520,70));
            p.refuseButton=Button("REFUSE ENTRY",p.reviewPanel.transform,new Vector2(300,-350),new Vector2(520,70));
            p.posterPanel=Box("Wanted Notice",root,Vector2.zero,new Vector2(1920,1080),new Color(.11f,.14f,.11f,.98f)).gameObject;
            TextAt("Heading",p.posterPanel.transform,"WANTED NOTICE",new Vector2(0,410),new Vector2(1700,80),42);
            p.noticePortrait=Portrait("Wanted Portrait",p.posterPanel.transform,new Vector2(-450,60),true);
            p.posterText=TextAt("Notice text",p.posterPanel.transform,"Compare the identifying mark.",new Vector2(320,100),new Vector2(900,470),27);
            p.ledgerText=TextAt("Visit history",p.posterPanel.transform,"Notice read: NO",new Vector2(0,-260),new Vector2(1650,110),21);
            p.posterClose=Button("CLOSE / ESC",p.posterPanel.transform,new Vector2(0,-410),new Vector2(500,65));
            p.reviewPanel.SetActive(false);p.posterPanel.SetActive(false);
        }
        static IdentityPortrait Portrait(string name,Transform parent,Vector2 pos,bool scar)
        {
            var root=new GameObject(name,typeof(RectTransform),typeof(IdentityPortrait));var rect=(RectTransform)root.transform;rect.SetParent(parent,false);
            rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(.5f,.5f);rect.anchoredPosition=pos;rect.sizeDelta=new Vector2(360,350);
            Box("Coat",rect,new Vector2(0,-125),new Vector2(210,110),new Color(.34f,.47f,.38f));
            var head=Box("Head",rect,new Vector2(0,25),new Vector2(215,240),new Color(.79f,.68f,.52f));head.GetComponent<Image>().sprite=disc;
            Box("Hat",rect,new Vector2(0,145),new Vector2(270,30),new Color(.22f,.20f,.17f));
            foreach(float x in new[]{-45f,45f}){var eye=Box("Eye",rect,new Vector2(x,40),new Vector2(15,20),new Color(.14f,.13f,.11f));eye.GetComponent<Image>().sprite=disc;}
            var mark=Box("Left Eye Scar",rect,new Vector2(-45,40),new Vector2(10,90),new Color(.65f,.16f,.13f));mark.localRotation=Quaternion.Euler(0,0,-12);
            var portrait=root.GetComponent<IdentityPortrait>();portrait.leftEyeScar=mark.gameObject;portrait.Show(scar);return portrait;
        }
        static void CopyPublicFields(Component source,Component target){foreach(var f in source.GetType().GetFields(BindingFlags.Public|BindingFlags.Instance)){var other=target.GetType().GetField(f.Name,BindingFlags.Public|BindingFlags.Instance);if(other!=null&&other.FieldType==f.FieldType)other.SetValue(target,f.GetValue(source));}}
        static void Folder(string path){if(AssetDatabase.IsValidFolder(path))return;var parent=Path.GetDirectoryName(path).Replace('\\','/');Folder(parent);if(string.IsNullOrEmpty(AssetDatabase.CreateFolder(parent,Path.GetFileName(path))))throw new IOException(path);}
        static RectTransform Box(string name,Transform parent,Vector2 pos,Vector2 size,Color color)
        {
            var go=new GameObject(name,typeof(RectTransform),typeof(Image));var r=(RectTransform)go.transform;r.SetParent(parent,false);
            r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);r.anchoredPosition=pos;r.sizeDelta=size;var image=go.GetComponent<Image>();image.color=color;image.raycastTarget=true;return r;
        }
        static Text TextAt(string name,Transform parent,string value,Vector2 pos,Vector2 size,int fontSize)
        {
            var go=new GameObject(name,typeof(RectTransform),typeof(Text));var r=(RectTransform)go.transform;r.SetParent(parent,false);
            r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);r.anchoredPosition=pos;r.sizeDelta=size;var t=go.GetComponent<Text>();t.font=font;t.text=value;t.fontSize=fontSize;
            t.color=new Color(.94f,.88f,.73f);t.alignment=TextAnchor.MiddleCenter;t.raycastTarget=false;return t;
        }
        static Button Button(string name,Transform parent,Vector2 pos,Vector2 size)
        {
            var r=Box(name,parent,pos,size,new Color(.32f,.45f,.36f));var b=r.gameObject.AddComponent<UnityEngine.UI.Button>();b.targetGraphic=r.GetComponent<Image>();
            var colors=b.colors;colors.disabledColor=new Color(.32f,.32f,.32f,.7f);b.colors=colors;TextAt("Label",r,name,Vector2.zero,size-new Vector2(12,4),22);return b;
        }
    }
}
