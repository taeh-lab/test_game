using System;
using System.IO;
using Merchant.Features.DayCycle;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Merchant.Features.GameFlow.Editor
{
    public static class BuildPlayableShop
    {
        public const string ScenePath="Assets/Merchant/Scenes/Integration/P5_PlayableShop.unity";
        public const string DataRoot="Assets/Merchant/Data/GameFlow";
        public const string PrefabRoot="Assets/Merchant/Prefabs/GameFlow";
        static Font font;
        [MenuItem("Tools/Merchant/P5/Open or Create Playable Shop")]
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
            foreach(var p in new[]{ScenePath,DataRoot+"/GameRun.asset",DataRoot+"/Progression.asset",PrefabRoot+"/PlayablePanel.prefab",PrefabRoot+"/Menus.prefab"})
                if(File.Exists(p))throw new IOException("Refusing to overwrite: "+p);
            Folder(DataRoot);Folder(PrefabRoot);
            if(!AssetDatabase.CopyAsset("Assets/Merchant/Scenes/Integration/P5_DailyShop.unity",ScenePath))throw new IOException("P5 daily scene is missing");
            var scene=EditorSceneManager.OpenScene(ScenePath);var old=UnityEngine.Object.FindFirstObjectByType<DailyShopWorkbench>();
            if(!old||!old.settings||!old.layout)throw new InvalidOperationException("P5 references are missing");
            old.enabled=false;PrefabUtility.RecordPrefabInstancePropertyModifications(old);
            var rules=UnityEngine.Object.Instantiate(old.settings);rules.name="GameRun";
            AssetDatabase.CreateAsset(rules,DataRoot+"/GameRun.asset");
            var progression=ScriptableObject.CreateInstance<ProgressionSettings>();AssetDatabase.CreateAsset(progression,DataRoot+"/Progression.asset");
            var shop=old.gameObject.AddComponent<PersistentShopWorkbench>();
            shop.layout=old.layout;shop.settings=rules;shop.endDayButton=old.endDayButton;shop.nextDayButton=old.nextDayButton;
            shop.dayLabel=old.dayLabel;shop.settlementText=old.settlementText;shop.settlementPanel=old.settlementPanel;
            font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var restart=Button("NEW RUN",shop.settlementPanel.transform,new Vector2(-250,-470),new Vector2(370,60));
            var toTitle=Button("RETURN TO TITLE",shop.settlementPanel.transform,new Vector2(250,-470),new Vector2(370,60));
            restart.gameObject.SetActive(false);toTitle.gameObject.SetActive(false);
            var presenter=shop.layout.customerPresenter;shop.layout.customerPresenter=null;
            PrefabUtility.SaveAsPrefabAssetAndConnect(shop.gameObject,PrefabRoot+"/PlayablePanel.prefab",InteractionMode.AutomatedAction);
            shop.layout.customerPresenter=presenter;PrefabUtility.RecordPrefabInstancePropertyModifications(shop.layout);
            shop.layout.canvas.enabled=false;PrefabUtility.RecordPrefabInstancePropertyModifications(shop.layout.canvas);

            var go=new GameObject("Shop Menus",typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster),typeof(ShopMenus));
            var canvas=go.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=200;
            var scaler=go.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(1920,1080);scaler.matchWidthOrHeight=.5f;
            var m=go.GetComponent<ShopMenus>();m.progression=progression;
            m.titlePanel=Panel("Title Screen",go.transform);Heading(m.titlePanel.transform,"THE LAST MERCHANT");
            TextAt("Subtitle",m.titlePanel.transform,"Return to your shop.",new Vector2(0,270),new Vector2(1500,50),24);
            m.titleNew=Button("NEW GAME",m.titlePanel.transform,new Vector2(-300,150),new Vector2(580,58));
            m.titleContinue=Button("CONTINUE",m.titlePanel.transform,new Vector2(-300,75),new Vector2(580,58));
            m.titleSettings=Button("SETTINGS",m.titlePanel.transform,new Vector2(-300,0),new Vector2(580,58));
            m.titlePerk=Button("BUY STARTER BONUS",m.titlePanel.transform,new Vector2(-300,-75),new Vector2(580,58));
            m.titleBackup=Button("RESTORE BACKUP",m.titlePanel.transform,new Vector2(-300,-150),new Vector2(580,58));
            m.titleInfo=TextAt("Progress",m.titlePanel.transform,"Inheritance: 0 P\nNo saved run yet",new Vector2(490,30),new Vector2(680,360),25);
            m.notice=TextAt("Message",m.titlePanel.transform,"Select NEW GAME to begin.",new Vector2(0,-360),new Vector2(1650,180),20);
            m.pausePanel=Panel("Pause Menu",go.transform);Heading(m.pausePanel.transform,"MENU");
            m.pauseResume=Button("RESUME",m.pausePanel.transform,new Vector2(0,180),new Vector2(580,60));
            m.pauseSave=Button("SAVE",m.pausePanel.transform,new Vector2(0,100),new Vector2(580,60));
            m.pauseSettings=Button("SETTINGS",m.pausePanel.transform,new Vector2(0,20),new Vector2(580,60));
            m.pauseTitle=Button("SAVE & RETURN TO TITLE",m.pausePanel.transform,new Vector2(0,-60),new Vector2(580,60));
            m.pauseInfo=TextAt("Pause message",m.pausePanel.transform,"",new Vector2(0,-250),new Vector2(1600,210),23);
            m.settingsPanel=Panel("Settings",go.transform);Heading(m.settingsPanel.transform,"SETTINGS");
            m.volumeLabel=TextAt("Volume label",m.settingsPanel.transform,"MASTER VOLUME / 100%",new Vector2(0,180),new Vector2(1300,70),30);
            var sliderRoot=Box("Volume",m.settingsPanel.transform,new Vector2(0,80),new Vector2(720,40),new Color(.16f,.22f,.19f));
            var slider=sliderRoot.gameObject.AddComponent<Slider>();
            var fill=Box("Fill",sliderRoot,Vector2.zero,new Vector2(720,18),new Color(.55f,.69f,.48f));
            fill.anchorMin=new Vector2(0,.5f);fill.anchorMax=new Vector2(1,.5f);fill.offsetMin=new Vector2(0,-9);fill.offsetMax=new Vector2(0,9);
            var handle=Box("Handle",sliderRoot,Vector2.zero,new Vector2(30,60),new Color(.94f,.87f,.65f));
            slider.fillRect=fill;slider.handleRect=handle;slider.targetGraphic=handle.GetComponent<Image>();slider.minValue=0;slider.maxValue=1;slider.value=1;
            m.volumeSlider=slider;
            TextAt("Settings help",m.settingsPanel.transform,"Volume is remembered when you return.",new Vector2(0,-30),new Vector2(1400,60),22);
            m.settingsBack=Button("BACK",m.settingsPanel.transform,new Vector2(0,-160),new Vector2(500,65));
            m.confirmPanel=Panel("Confirmation",go.transform);
            m.confirmText=TextAt("Question",m.confirmPanel.transform,"Start a new run?",new Vector2(0,90),new Vector2(1600,340),31);
            m.confirmYes=Button("CONFIRM",m.confirmPanel.transform,new Vector2(-280,-200),new Vector2(450,65));
            m.confirmNo=Button("CANCEL",m.confirmPanel.transform,new Vector2(280,-200),new Vector2(450,65));
            m.menuButton=Button("MENU / ESC",go.transform,new Vector2(810,410),new Vector2(240,45));m.menuButton.gameObject.SetActive(false);
            m.pausePanel.SetActive(false);m.settingsPanel.SetActive(false);m.confirmPanel.SetActive(false);
            // Save only internal menu references; gameplay objects remain explicit scene overrides.
            PrefabUtility.SaveAsPrefabAssetAndConnect(go,PrefabRoot+"/Menus.prefab",InteractionMode.AutomatedAction);
            m.workbench=shop;m.resultNew=restart;m.resultTitle=toTitle;PrefabUtility.RecordPrefabInstancePropertyModifications(m);
            EditorSceneManager.MarkSceneDirty(scene);if(!EditorSceneManager.SaveScene(scene))throw new IOException("Cannot save playable shop");
            Selection.activeGameObject=go;return ScenePath;
        }
        static void Folder(string path){if(AssetDatabase.IsValidFolder(path))return;var p=Path.GetDirectoryName(path).Replace('\\','/');Folder(p);if(string.IsNullOrEmpty(AssetDatabase.CreateFolder(p,Path.GetFileName(path))))throw new IOException(path);}
        static GameObject Panel(string name,Transform parent)=>Box(name,parent,Vector2.zero,new Vector2(1920,1080),new Color(.08f,.13f,.11f,.97f)).gameObject;
        static void Heading(Transform parent,string title)=>TextAt("Heading",parent,title,new Vector2(0,370),new Vector2(1700,90),48);
        static RectTransform Box(string name,Transform parent,Vector2 pos,Vector2 size,Color color)
        {
            var go=new GameObject(name,typeof(RectTransform),typeof(Image));var r=(RectTransform)go.transform;
            r.SetParent(parent,false);r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);r.anchoredPosition=pos;r.sizeDelta=size;
            var image=go.GetComponent<Image>();image.color=color;image.raycastTarget=true;return r;
        }
        static Text TextAt(string name,Transform parent,string value,Vector2 pos,Vector2 size,int fontSize)
        {
            var go=new GameObject(name,typeof(RectTransform),typeof(Text));var r=(RectTransform)go.transform;
            r.SetParent(parent,false);r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);r.anchoredPosition=pos;r.sizeDelta=size;
            var text=go.GetComponent<Text>();text.font=font;text.text=value;text.fontSize=fontSize;text.color=new Color(.94f,.88f,.73f);
            text.alignment=TextAnchor.MiddleCenter;text.raycastTarget=false;return text;
        }
        static Button Button(string name,Transform parent,Vector2 pos,Vector2 size)
        {
            var rect=Box(name,parent,pos,size,new Color(.32f,.44f,.35f));var b=rect.gameObject.AddComponent<UnityEngine.UI.Button>();b.targetGraphic=rect.GetComponent<Image>();
            var colors=b.colors;colors.disabledColor=new Color(.32f,.32f,.32f,.7f);b.colors=colors;TextAt("Label",rect,name,Vector2.zero,size-new Vector2(12,4),21);return b;
        }
    }
}
