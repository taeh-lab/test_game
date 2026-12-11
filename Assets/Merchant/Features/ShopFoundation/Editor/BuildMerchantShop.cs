using System;
using System.IO;
using LastForge.P2;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Merchant.Features.ShopFoundation.Editor
{
    public static class BuildMerchantShop
    {
        public const string ScenePath="Assets/Merchant/Scenes/Shop/MerchantShop.unity",Prefabs="Assets/Merchant/Prefabs/Shop";
        static Font font;static Sprite square,disc;
        [MenuItem("Tools/Merchant/Foundation/Open or Build Shared Shop")]
        public static void OpenOrBuild(){Idle();if(File.Exists(ScenePath))EditorSceneManager.OpenScene(ScenePath);else Build();}
        static void Idle(){if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Exit Play first");for(int i=0;i<UnityEngine.SceneManagement.SceneManager.sceneCount;i++)if(UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).isDirty)throw new InvalidOperationException("Save scene changes first");}
        public static string Build()
        {
            Idle();if(File.Exists(ScenePath)||AssetDatabase.IsValidFolder(Prefabs))throw new IOException("Shared shop outputs already exist");
            var catalog=ShopCsvImporter.Import();ShopCsvImporter.Folder(Prefabs);
            if(!AssetDatabase.CopyAsset("Assets/Merchant/Scenes/Atmosphere/P2_Atmosphere.unity",ScenePath))throw new IOException("P2 source missing");
            var scene=EditorSceneManager.OpenScene(ScenePath);catalog=AssetDatabase.LoadAssetAtPath<ShopCatalog>(ShopCsvImporter.Output);if(!catalog)throw new IOException("Imported catalog unavailable");var oldUI=GameObject.Find("Shop Canvas");if(oldUI)oldUI.SetActive(false);
            font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");square=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Merchant/Art/Shop/Square.asset");disc=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Merchant/Art/Shop/Disc.asset");
            var root=new GameObject("Shop Composition");var app=root.AddComponent<ShopApplication>();app.catalog=catalog;root.AddComponent<ShopFeedback>().source=app;
            var canvas=Canvas("Shared Shop",20);var table=canvas.gameObject.AddComponent<TableSurface>();app.table=table;table.canvas=canvas;
            var trade=canvas.gameObject.AddComponent<TradePanelView>();app.trade=trade;trade.canvas=canvas;
            var input=canvas.gameObject.AddComponent<TableInputRouter>();app.input=input;
            var identity=canvas.gameObject.AddComponent<IdentityPanelView>();app.identity=identity;
            var zoom=canvas.gameObject.AddComponent<ZoomView>();app.zoom=zoom;
            var parent=canvas.transform;
            Box("Header",parent,new Vector2(0,495),new Vector2(1920,90));TextAt("Title",parent,"THE LAST MERCHANT / SHARED SHOP",new Vector2(-350,505),new Vector2(1150,42),28);
            trade.gold=TextAt("Gold",parent,"GOLD",new Vector2(750,505),new Vector2(380,42),28);
            trade.day=TextAt("Day",parent,"CSV RULES",new Vector2(0,465),new Vector2(720,25),16);
            Weather(parent);
            trade.visitor=TextAt("Visitor",parent,"NO VISITOR",new Vector2(610,160),new Vector2(650,90),26);
            Box("Table",parent,new Vector2(0,-335),new Vector2(1920,410));
            table.offer=Box("Visitor Offer",parent,new Vector2(-790,-325),new Vector2(240,230));TextAt("Offer title",parent,"VISITOR GOODS",new Vector2(-790,-175),new Vector2(270,30),19);
            table.counter=Box("Counter Drop Zone",parent,new Vector2(-270,-315),new Vector2(800,250));TextAt("Counter title",parent,"YOUR COUNTER",new Vector2(-270,-170),new Vector2(750,30),20);
            table.slots=new RectTransform[catalog.database.rules.slots];
            for(int i=0;i<table.slots.Length;i++){var p=new Vector2(265+i%2*170,-220-i/2*93);table.slots[i]=Box("Drawer Slot "+i,parent,p,new Vector2(145,78));TextAt("Number",table.slots[i],(i+1).ToString(),new Vector2(-60,26),new Vector2(25,20),11);}
            trade.next=Btn("NEXT VISITOR",parent,new Vector2(750,-200),new Vector2(350,48));trade.buy=Btn("BUY / PAY",parent,new Vector2(750,-260),new Vector2(350,48));
            trade.sell=Btn("SELL SELECTED",parent,new Vector2(750,-320),new Vector2(350,48));trade.decline=Btn("DECLINE OFFER",parent,new Vector2(750,-380),new Vector2(350,48));trade.endDay=Btn("END DAY",parent,new Vector2(750,-440),new Vector2(350,42));
            trade.selected=TextAt("Selected",parent,"Select an item",new Vector2(-280,-463),new Vector2(1200,30),16);trade.status=TextAt("Status",parent,"Ready",new Vector2(0,-510),new Vector2(1820,40),18);
            var item=Box("Item Object",null,Vector2.zero,new Vector2(110,78));var itemView=item.gameObject.AddComponent<ItemObject>();
            itemView.icon=Box("Icon",item,new Vector2(0,12),new Vector2(45,40),Color.white).GetComponent<Image>();itemView.icon.preserveAspect=true;
            itemView.label=TextAt("Label",item,"ITEM",new Vector2(0,-23),new Vector2(108,29),11);table.itemPrefab=Save(itemView,"Item.prefab");
            var lens=Box("Magnifier Object",null,Vector2.zero,new Vector2(125,100));var lensView=lens.gameObject.AddComponent<MagnifierObject>();
            var glass=Box("Lens",lens,new Vector2(-8,8),new Vector2(63,63),new Color(.8f,.83f,.64f));glass.GetComponent<Image>().sprite=disc;
            Box("Handle",lens,new Vector2(25,-23),new Vector2(12,50),new Color(.35f,.28f,.18f)).localRotation=Quaternion.Euler(0,0,-40);
            lensView.label=TextAt("Name",lens,catalog.database.tools[0].name,new Vector2(0,-42),new Vector2(122,23),10);
            var lensPrefab=Save(lensView,"Magnifier.prefab");var lensObject=((GameObject)PrefabUtility.InstantiatePrefab(lensPrefab.gameObject,parent)).GetComponent<MagnifierObject>();lensObject.Rect.anchoredPosition=new Vector2(-650,-75);
            var paper=Box("Wanted Notice Object",null,Vector2.zero,new Vector2(100,95));var noticeObject=paper.gameObject.AddComponent<NoticeObject>();paper.GetComponent<Image>().sprite=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Merchant/Art/MerchantUI/paper_folded.png");
            TextAt("Name",paper,"WANTED",new Vector2(0,-42),new Vector2(100,22),12);var paperPrefab=Save(noticeObject,"WantedNotice.prefab");
            var paperObject=((GameObject)PrefabUtility.InstantiatePrefab(paperPrefab.gameObject,parent)).GetComponent<NoticeObject>();paperObject.Rect.anchoredPosition=new Vector2(-820,-75);input.tools=new TableActor[]{lensObject,paperObject};
            TextAt("Instructions",parent,"Drag the lens over an item, or bring an owned item to the lens.\nClick the wanted paper to compare visitor marks.",new Vector2(-550,80),new Vector2(700,120),20);
            IdentityUI(identity,parent);ZoomUI(zoom,parent);SettlementUI(trade,parent);
            var menus=Canvas("Shared Menus",200).gameObject.AddComponent<ShopMenuView>();app.menus=menus;MenuUI(menus);
            app.customer=Customer();canvas.enabled=false;EditorSceneManager.MarkSceneDirty(scene);
            if(!EditorSceneManager.SaveScene(scene))throw new IOException("Could not save shared shop");SetupEvaluationSlice.Setup();Merchant.Features.Progression.Editor.SetupProgression.Setup();Selection.activeGameObject=root;return ScenePath;
        }
        static void Weather(Transform parent)
        {
            var p=UnityEngine.Object.FindFirstObjectByType<P2Atmosphere>();
            p.rainButton=Btn("RAIN",parent,new Vector2(-800,410),new Vector2(135,40));p.snowButton=Btn("SNOW",parent,new Vector2(-650,410),new Vector2(135,40));p.fogButton=Btn("FOG",parent,new Vector2(-500,410),new Vector2(135,40));
            p.nightButton=Btn("NIGHT",parent,new Vector2(-350,410),new Vector2(135,40));p.walkersButton=Btn("WALKERS",parent,new Vector2(-200,410),new Vector2(135,40));p.soundButton=Btn("SOUND",parent,new Vector2(-50,410),new Vector2(135,40));
            p.headline=TextAt("Weather",parent,"",new Vector2(-650,465),new Vector2(570,25),14);p.detail=TextAt("Ambience",parent,"",new Vector2(650,465),new Vector2(570,25),14);
        }
        static void IdentityUI(IdentityPanelView v,Transform root)
        {
            v.review=Panel("Visitor Review",root);TextAt("Heading",v.review.transform,"CHECK THE VISITOR",new Vector2(0,410),new Vector2(1700,70),40);
            v.visitorScar=Portrait(v.review.transform,new Vector2(-430,50));v.nameLabel=TextAt("Name",v.review.transform,"",new Vector2(350,230),new Vector2(850,65),30);
            v.feature=TextAt("Feature",v.review.transform,"",new Vector2(350,90),new Vector2(850,180),25);v.hint=TextAt("Hint",v.review.transform,"",new Vector2(350,-60),new Vector2(850,100),21);
            v.openPoster=Btn("VIEW WANTED NOTICE",v.review.transform,new Vector2(-430,-180),new Vector2(580,58));v.examine=Btn("EXAMINE VISITOR",v.review.transform,new Vector2(350,-180),new Vector2(580,58));
            v.allow=Btn("ALLOW TRADE",v.review.transform,new Vector2(-300,-350),new Vector2(520,70));v.refuse=Btn("REFUSE ENTRY",v.review.transform,new Vector2(300,-350),new Vector2(520,70));
            v.poster=Panel("Wanted Document",root);TextAt("Heading",v.poster.transform,"WANTED NOTICE",new Vector2(0,410),new Vector2(1700,70),40);v.noticeScar=Portrait(v.poster.transform,new Vector2(-430,50));
            v.notice=TextAt("Notice",v.poster.transform,"",new Vector2(350,100),new Vector2(850,450),27);v.history=TextAt("History",v.poster.transform,"",new Vector2(0,-260),new Vector2(1650,110),21);
            v.closePoster=Btn("CLOSE / ESC",v.poster.transform,new Vector2(0,-410),new Vector2(500,65));v.review.SetActive(false);v.poster.SetActive(false);
        }
        static GameObject Portrait(Transform parent,Vector2 pos)
        {
            var root=Box("Portrait",parent,pos,new Vector2(320,350));Box("Coat",root,new Vector2(0,-125),new Vector2(210,110));
            Box("Head",root,new Vector2(0,25),new Vector2(215,240),new Color(.79f,.68f,.52f)).GetComponent<Image>().sprite=disc;Box("Hat",root,new Vector2(0,145),new Vector2(270,30));
            foreach(float x in new[]{-45f,45f})Box("Eye",root,new Vector2(x,40),new Vector2(15,20),Color.black).GetComponent<Image>().sprite=disc;
            var scar=Box("Scar",root,new Vector2(-45,40),new Vector2(10,90),new Color(.65f,.16f,.13f));scar.localRotation=Quaternion.Euler(0,0,-12);return scar.gameObject;
        }
        static void ZoomUI(ZoomView v,Transform root)
        {
            v.panel=Box("Tool Preview",root,new Vector2(200,100),new Vector2(600,400)).gameObject;
            v.image=Box("Magnified Image",v.panel.transform,new Vector2(-180,20),new Vector2(180,180),Color.white).GetComponent<Image>();v.image.preserveAspect=true;
            v.text=TextAt("Finding",v.panel.transform,"",new Vector2(120,20),new Vector2(290,260),22);v.close=Btn("CLOSE / ESC",v.panel.transform,new Vector2(0,-140),new Vector2(300,42));v.panel.SetActive(false);
        }
        static void SettlementUI(TradePanelView v,Transform root)
        {
            v.settlement=Panel("Settlement",root);v.summary=TextAt("Summary",v.settlement.transform,"",new Vector2(0,70),new Vector2(1450,760),30);
            v.nextDay=Btn("NEXT DAY",v.settlement.transform,new Vector2(0,-390),new Vector2(420,65));v.restart=Btn("NEW RUN",v.settlement.transform,new Vector2(-250,-470),new Vector2(370,60));v.title=Btn("RETURN TO TITLE",v.settlement.transform,new Vector2(250,-470),new Vector2(370,60));v.settlement.SetActive(false);
        }
        static void MenuUI(ShopMenuView m)
        {
            var root=m.transform;m.title=Panel("Title",root);Heading(m.title.transform,"THE LAST MERCHANT");
            m.newRun=Btn("NEW RUN",m.title.transform,new Vector2(-350,230),new Vector2(580,58));m.continueRun=Btn("CONTINUE",m.title.transform,new Vector2(-350,150),new Vector2(580,58));m.difficulty=Btn("DIFFICULTY",m.title.transform,new Vector2(-350,70),new Vector2(580,58));
            m.relicsOpen=Btn("RELICS",m.title.transform,new Vector2(-350,-10),new Vector2(580,58));m.settingsOpen=Btn("SETTINGS",m.title.transform,new Vector2(-350,-90),new Vector2(580,58));m.recover=Btn("RESTORE BACKUP",m.title.transform,new Vector2(-350,-170),new Vector2(580,58));m.titleInfo=TextAt("Profile",m.title.transform,"CSV FOUNDATION",new Vector2(500,70),new Vector2(750,450),24);
            m.pause=Panel("Pause",root);Heading(m.pause.transform,"MENU");m.resume=Btn("RESUME",m.pause.transform,new Vector2(0,180),new Vector2(580,60));m.save=Btn("SAVE",m.pause.transform,new Vector2(0,100),new Vector2(580,60));m.pauseSettings=Btn("SETTINGS",m.pause.transform,new Vector2(0,20),new Vector2(580,60));m.returnTitle=Btn("SAVE & RETURN TO TITLE",m.pause.transform,new Vector2(0,-60),new Vector2(580,60));m.pauseInfo=TextAt("Message",m.pause.transform,"",new Vector2(0,-250),new Vector2(1600,210),23);
            m.settings=Panel("Settings",root);Heading(m.settings.transform,"SETTINGS");m.volumeLabel=TextAt("Volume",m.settings.transform,"",new Vector2(0,150),new Vector2(1300,80),30);m.volumeDown=Btn("VOLUME -10%",m.settings.transform,new Vector2(-220,20),new Vector2(400,65));m.volumeUp=Btn("VOLUME +10%",m.settings.transform,new Vector2(220,20),new Vector2(400,65));m.settingsBack=Btn("BACK",m.settings.transform,new Vector2(0,-230),new Vector2(500,65));
            m.confirm=Panel("Confirm",root);m.confirmation=TextAt("Question",m.confirm.transform,"",new Vector2(0,100),new Vector2(1600,350),31);m.confirmYes=Btn("CONFIRM",m.confirm.transform,new Vector2(-280,-200),new Vector2(450,65));m.confirmNo=Btn("CANCEL",m.confirm.transform,new Vector2(280,-200),new Vector2(450,65));
            m.relics=Panel("Relics",root);Heading(m.relics.transform,"RELICS / NEXT RUN");m.relicRows=Box("Relic Rows",m.relics.transform,Vector2.zero,new Vector2(1500,600));
            m.previousPage=Btn("PREVIOUS",m.relics.transform,new Vector2(-400,-350),new Vector2(320,55));m.nextPage=Btn("NEXT",m.relics.transform,new Vector2(400,-350),new Vector2(320,55));m.unequip=Btn("UNEQUIP ALL",m.relics.transform,new Vector2(0,-350),new Vector2(350,55));m.relicsBack=Btn("BACK",m.relics.transform,new Vector2(0,-470),new Vector2(500,60));
            var row=Box("Relic Row",null,Vector2.zero,new Vector2(1450,95));var view=row.gameObject.AddComponent<RelicRowView>();view.label=TextAt("Name",row,"",new Vector2(-260,0),new Vector2(850,90),19);view.buy=Btn("BUY",row,new Vector2(300,0),new Vector2(220,55));view.equip=Btn("EQUIP",row,new Vector2(560,0),new Vector2(220,55));m.relicPrefab=Save(view,"RelicRow.prefab");
            m.menu=Btn("MENU / ESC",root,new Vector2(810,410),new Vector2(240,45));m.menu.gameObject.SetActive(false);m.pause.SetActive(false);m.settings.SetActive(false);m.confirm.SetActive(false);m.relics.SetActive(false);
        }
        static CustomerObject Customer()
        {
            var anchor=GameObject.Find("CustomerAnchor").transform;var root=new GameObject("Shared Customer",typeof(CustomerObject));root.transform.SetParent(anchor,false);
            var body=new GameObject("Body");body.transform.SetParent(root.transform,false);var view=root.GetComponent<CustomerObject>();view.body=body;
            Part("Coat",body.transform,square,new Vector2(0,.5f),new Vector2(1.25f,1.8f),new Color(.35f,.48f,.39f),1);Part("Head",body.transform,disc,new Vector2(0,1.85f),new Vector2(.75f,.85f),new Color(.79f,.68f,.52f),2);Part("Hat",body.transform,square,new Vector2(0,2.22f),new Vector2(1.1f,.18f),new Color(.22f,.20f,.17f),3);
            foreach(float x in new[]{-.16f,.16f})Part("Eye",body.transform,disc,new Vector2(x,1.94f),new Vector2(.06f,.08f),Color.black,4);
            view.scar=Part("Scar",body.transform,square,new Vector2(-.16f,1.94f),new Vector2(.055f,.3f),new Color(.65f,.16f,.13f),5).gameObject;view.scar.transform.localRotation=Quaternion.Euler(0,0,-12);body.SetActive(false);
            PrefabUtility.SaveAsPrefabAssetAndConnect(root,Prefabs+"/Customer.prefab",InteractionMode.AutomatedAction);return view;
        }
        static SpriteRenderer Part(string name,Transform parent,Sprite sprite,Vector2 pos,Vector2 size,Color color,int order){var g=new GameObject(name,typeof(SpriteRenderer));g.transform.SetParent(parent,false);g.transform.localPosition=pos;var r=g.GetComponent<SpriteRenderer>();r.sprite=sprite;r.drawMode=SpriteDrawMode.Sliced;r.size=size;r.color=color;r.sortingLayerName="Customer";r.sortingOrder=order;return r;}
        static T Save<T>(T component,string name)where T:Component{var prefab=PrefabUtility.SaveAsPrefabAsset(component.gameObject,Prefabs+"/"+name).GetComponent<T>();UnityEngine.Object.DestroyImmediate(component.gameObject);return prefab;}
        static Canvas Canvas(string name,int order){var go=new GameObject(name,typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));var c=go.GetComponent<Canvas>();c.renderMode=RenderMode.ScreenSpaceOverlay;c.sortingOrder=order;var s=go.GetComponent<CanvasScaler>();s.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;s.referenceResolution=new Vector2(1920,1080);s.matchWidthOrHeight=.5f;return c;}
        static GameObject Panel(string name,Transform parent)=>Box(name,parent,Vector2.zero,new Vector2(1920,1080),new Color(.08f,.13f,.11f,.97f),true).gameObject;
        static void Heading(Transform parent,string value)=>TextAt("Heading",parent,value,new Vector2(0,410),new Vector2(1700,80),42);
        static RectTransform Box(string name,Transform parent,Vector2 pos,Vector2 size,Color? color=null,bool blocks=false){var g=new GameObject(name,typeof(RectTransform),typeof(Image));var r=(RectTransform)g.transform;r.SetParent(parent,false);r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);r.anchoredPosition=pos;r.sizeDelta=size;var image=g.GetComponent<Image>();image.color=color??new Color(.19f,.27f,.23f);image.raycastTarget=blocks;return r;}
        static Text TextAt(string name,Transform parent,string value,Vector2 pos,Vector2 size,int fontSize){var g=new GameObject(name,typeof(RectTransform),typeof(Text));var r=(RectTransform)g.transform;r.SetParent(parent,false);r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);r.anchoredPosition=pos;r.sizeDelta=size;var t=g.GetComponent<Text>();t.font=font;t.text=value;t.fontSize=fontSize;t.color=new Color(.94f,.88f,.73f);t.alignment=TextAnchor.MiddleCenter;t.raycastTarget=false;return t;}
        static Button Btn(string text,Transform parent,Vector2 pos,Vector2 size){var r=Box(text,parent,pos,size,new Color(.32f,.45f,.36f),true);var b=r.gameObject.AddComponent<Button>();b.targetGraphic=r.GetComponent<Image>();var colors=b.colors;colors.disabledColor=new Color(.32f,.32f,.32f,.7f);b.colors=colors;TextAt("Label",r,text,Vector2.zero,size-new Vector2(12,4),21);return b;}
    }
}
