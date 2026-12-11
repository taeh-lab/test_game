using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Rendering.Universal;

namespace Merchant.ArtTestPacks.Editor
{
    public static class ArtPackBuilder
    {
        public const string Root = "Assets/Merchant/Art/ArtTestPacks";
        public const string Generated = Root + "/Generated";
        public const string Preview = Generated + "/Scenes/10_AssembledShowcase.unity";
        static Font font;
        static readonly List<MotionEffect> motions = new List<MotionEffect>();
        static Color C(string hex) { ColorUtility.TryParseHtmlString("#" + hex, out var c); return c; }
        static Sprite Sprite(string name) { return AssetDatabase.LoadAssetAtPath<Sprite>(Generated + "/Art/" + name + ".png"); }
        static AudioClip Clip(string name) { return AssetDatabase.LoadAssetAtPath<AudioClip>(Generated + "/Art/" + name + ".wav"); }
        static RectTransform Rect(string name, Transform parent, Vector2 p, Vector2 size)
        {
            var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>(); r.SetParent(parent, false); r.anchorMin = r.anchorMax = r.pivot = new Vector2(.5f, .5f); r.anchoredPosition = p; r.sizeDelta = size; return r;
        }
        static Image Box(string name, Transform parent, Vector2 p, Vector2 size, string color, string sprite = "tile", bool raycast = false)
        {
            var r = Rect(name,parent,p,size); var i=r.gameObject.AddComponent<Image>(); i.color=C(color); i.sprite=Sprite(sprite); i.raycastTarget=raycast; return i;
        }
        static Text Label(string name, Transform parent,string text,Vector2 p,Vector2 size,int fontSize=18,string color="E5D3AB",TextAnchor align=TextAnchor.MiddleLeft)
        {
            var r=Rect(name,parent,p,size);var t=r.gameObject.AddComponent<Text>();t.font=font;t.fontSize=fontSize;t.color=C(color);t.text=text;t.alignment=align;t.raycastTarget=false;t.horizontalOverflow=HorizontalWrapMode.Wrap;t.verticalOverflow=VerticalWrapMode.Truncate;return t;
        }
        static Button Button(string name,Transform parent,Vector2 p,Vector2 size,UnityAction action)
        {
            var image=Box(name,parent,p,size,"31494B","tile",true);var b=image.gameObject.AddComponent<Button>();b.targetGraphic=image; var colors=b.colors;colors.highlightedColor=C("B2CDBD");colors.pressedColor=C("D8AD68");colors.disabledColor=C("555F5D");b.colors=colors;
            Label("Caption",image.transform,name,Vector2.zero,size-Vector2.one*8,16,"E5D3AB",TextAnchor.MiddleCenter);
            if(action!=null)UnityEventTools.AddPersistentListener(b.onClick,action);return b;
        }
        static void Folder(string path) { if(AssetDatabase.IsValidFolder(path))return; string parent=path.Substring(0,path.LastIndexOf('/'));Folder(parent);AssetDatabase.CreateFolder(parent,path.Substring(path.LastIndexOf('/')+1)); }
        static void RequireIdle()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)throw new InvalidOperationException("Stop Play Mode / wait for compilation.");
        }
        [MenuItem("Tools/Merchant/Art Test Packs/1 - Build New Samples")]
        public static void BuildAll()
        {
            RequireIdle();font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Folder(Generated+"/Art");Folder(Generated+"/Profiles");Folder(Generated+"/Scenes");Folder(Generated+"/Prefabs");
            OriginalSampleArt.Generate(Generated+"/Art");
            var profiles=Profiles();
            Build(9,"09_ObjectUi",profiles);Build(6,"06_LayerSpace",profiles);Build(7,"07_Weather",profiles);Build(8,"08_Characters",profiles);Build(10,"10_AssembledShowcase",profiles);
            BuildLighting();
            AssetDatabase.Refresh(); Debug.Log("Art Test Packs: five pack samples + URP lighting sample built. No Play Mode or game integration performed.");
        }
        [MenuItem("Tools/Merchant/Art Test Packs/2 - Open Assembled Showcase")]
        public static void OpenPreview()
        {
            RequireIdle();for(int i=0;i<SceneManager.sceneCount;i++)if(SceneManager.GetSceneAt(i).isDirty)throw new InvalidOperationException("Current scene has unsaved changes; save them before opening the showcase.");
            if(!File.Exists(Preview))throw new FileNotFoundException("Build the art samples first.",Preview);
            EditorSceneManager.OpenScene(Preview,OpenSceneMode.Single);
        }
        static WeatherProfile[] Profiles()
        {
            string[] names={"01_ClearDay","02_RainyAfternoon","03_Storm","04_Snowfall","05_HeavyFog","06_DustySun","07_ChimneySmoke","08_Embers","09_ClearNight","10_GentleRain"};
            WeatherStyle[] modes={WeatherStyle.Clear,WeatherStyle.Rain,WeatherStyle.Rain,WeatherStyle.Snow,WeatherStyle.Fog,WeatherStyle.Dust,WeatherStyle.Smoke,WeatherStyle.Fire,WeatherStyle.Clear,WeatherStyle.Rain};
            float[] speeds={0,400,650,65,0,15,40,90,0,240};float[] density={0,.65f,1,.45f,.8f,.25f,.22f,.4f,0,.25f};
            var result=new WeatherProfile[names.Length];
            for(int i=0;i<names.Length;i++) {
                string path=Generated+"/Profiles/"+names[i]+".asset";result[i]=AssetDatabase.LoadAssetAtPath<WeatherProfile>(path);if(result[i])continue;
                var p=ScriptableObject.CreateInstance<WeatherProfile>();p.name=names[i];p.style=modes[i];p.speed=speeds[i];p.density=density[i];p.wind=i==2?-90:-20;
                p.sky=i==8?C("324959"):i==2?C("637D88"):i==0?Color.white:C("B5CDD1");p.tint=i==8?new Color(.05f,.12f,.22f,.35f):new Color(.12f,.2f,.25f,.1f);p.particle=i==7?C("E6B56F"):new Color(.8f,.9f,.94f,.6f);
                p.lightning=i==2;p.windowStreaks=modes[i]==WeatherStyle.Rain;p.ambience=modes[i]==WeatherStyle.Rain?Clip("rain_loop"):i==7?Clip("fire_loop"):Clip("wind_loop");p.volume=.2f;AssetDatabase.CreateAsset(p,path);result[i]=p;
            }
            return result;
        }
        static void Build(int pack,string name,WeatherProfile[] profiles)
        {
            string path=Generated+"/Scenes/"+name+".unity";if(File.Exists(path))return;
            Scene previous=SceneManager.GetActiveScene();var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);SceneManager.SetActiveScene(scene);
            try {
                motions.Clear();
                var root=new GameObject("ArtTest_"+name);
                var camera=new GameObject("Preview Camera",typeof(Camera),typeof(AudioListener));camera.transform.SetParent(root.transform);camera.transform.position=new Vector3(0,0,-10);camera.GetComponent<Camera>().backgroundColor=C("17282E");camera.GetComponent<Camera>().clearFlags=CameraClearFlags.SolidColor;camera.GetComponent<Camera>().orthographic=true;
                var ui=new GameObject("Presentation Canvas",typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));ui.transform.SetParent(root.transform,false);var canvas=ui.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;
                var scaler=ui.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1600,900);scaler.matchWidthOrHeight=.5f;
                var events=new GameObject("Preview Input",typeof(EventSystem),typeof(InputSystemUIInputModule));events.transform.SetParent(root.transform,false);events.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
                var signals=root.AddComponent<PresentationSignal>();var controls=root.AddComponent<ShowcaseControls>();controls.signals=signals;controls.weatherProfiles=profiles;controls.items=Array.Empty<DraggableView>();
                Transform screen=ui.transform;
                Box("Background",screen,Vector2.zero,new Vector2(1600,900),"17282E");
                Label("Heading",screen,"MERCHANT / ART TEST ATELIER",new Vector2(-210,400),new Vector2(1080,45),30);
                Label("Subheading",screen,"PACK "+pack+"  /  REPLACEABLE VISUALS + PRESENTATION INPUT",new Vector2(-210,359),new Vector2(1080,30),16,"9DB5B4");
                var room=Box("Room",screen,new Vector2(-210,90),new Vector2(1100,470),"253B3F");
                var window=Box("Window Mask",room.transform,new Vector2(-130,35),new Vector2(800,350),"FFFFFF");window.gameObject.AddComponent<RectMask2D>();
                var sky=Box("City",window.transform,Vector2.zero,new Vector2(900,400),"FFFFFF","city_day");
                var backdrop=sky.gameObject.AddComponent<BackdropView>();backdrop.target=sky;backdrop.variants=new[]{Sprite("city_day"),Sprite("city_night"),Sprite("city_evening")};
                var near=Rect("Near Layer",window.transform,Vector2.zero,new Vector2(900,350));
                for(int i=0;i<6;i++) {Box("Lamp Post "+i,near,new Vector2(-420+i*180,-30),new Vector2(8,220),"2C4146");Box("Lamp Glow "+i,near,new Vector2(-420+i*180,80),new Vector2(58,80),"B89460","halo");}
                // A repeated strip has three copies; repeatWidth matches the spacing.
                var strip=Rect("Repeating Street",window.transform,new Vector2(0,-137),new Vector2(3000,20));
                for(int i=-1;i<=1;i++) { var tile=Box("Street Tile "+i,strip,new Vector2(i*1000,0),new Vector2(1000,26),"3F5558");for(int k=0;k<10;k++)Box("Road mark",tile.transform,new Vector2(-450+k*100,0),new Vector2(42,2),"8B9B93"); }
                if(pack==6||pack==10) {
                    var parallax=room.gameObject.AddComponent<LayerParallax>();parallax.layers=new[]{new ParallaxLayer{target=sky.rectTransform,pointerRange=new Vector2(8,4)},new ParallaxLayer{target=near,pointerRange=new Vector2(24,8)},new ParallaxLayer{target=strip,pointerRange=new Vector2(18,0),scrollVelocity=new Vector2(-18,0),repeatWidth=1000}};controls.parallax=parallax;
                }
                if(pack==8||pack==10) {
                    var walkerRoot=Rect("Walker Paths",window.transform,Vector2.zero,window.rectTransform.sizeDelta);
                    var walkers=walkerRoot.gameObject.AddComponent<PasserbyView>();walkers.bounds=walkerRoot;walkers.signals=signals;walkers.template=Box("Walker Template",walkerRoot,Vector2.zero,new Vector2(58,110),"FFFFFF","walker0");walkers.appearances=new Sprite[6];for(int i=0;i<6;i++)walkers.appearances[i]=Sprite("walker"+i);controls.walkers=walkers;
                }
                if(pack==7||pack==10) {
                    var layer=Rect("Weather Mask",window.transform,Vector2.zero,window.rectTransform.sizeDelta);layer.gameObject.AddComponent<RectMask2D>();var weather=layer.gameObject.AddComponent<WeatherView>();weather.bounds=layer;weather.sky=sky;weather.profile=profiles[1];weather.signals=signals;
                    weather.particleTemplate=Box("Particle Template",layer,Vector2.zero,new Vector2(3,30),"FFFFFF","rain");weather.splashTemplate=Box("Splash Template",layer,Vector2.zero,new Vector2(25,8),"FFFFFF","splash");weather.streakTemplate=Box("Window Streak Template",layer,Vector2.zero,new Vector2(3,65),"AEC8D3","streak");
                    weather.rain=Sprite("rain");weather.snow=Sprite("snow");weather.fog=Sprite("fog");weather.dust=Sprite("dust");weather.smoke=Sprite("smoke");weather.fire=Sprite("fire");
                    weather.lightningOverlay=Box("Lightning",window.transform,Vector2.zero,window.rectTransform.sizeDelta,"FFFFFF");weather.lightningOverlay.color=Color.clear;
                    weather.ambientA=root.AddComponent<AudioSource>();weather.ambientB=root.AddComponent<AudioSource>();weather.ambientA.playOnAwake=weather.ambientB.playOnAwake=false;controls.weather=weather;
                }
                // Stationary foreground frame occludes background layers.
                Box("Window left",room.transform,new Vector2(-540,35),new Vector2(22,370),"B08F61");Box("Window right",room.transform,new Vector2(280,35),new Vector2(22,370),"B08F61");Box("Window mullion",room.transform,new Vector2(-130,35),new Vector2(12,350),"526661");
                Box("Window sill",room.transform,new Vector2(-130,-145),new Vector2(845,20),"B08F61");Box("Window top",room.transform,new Vector2(-130,215),new Vector2(845,20),"B08F61");
                for(int i=0;i<3;i++){Box("Shelf",room.transform,new Vector2(420,130-i*125),new Vector2(210,12),"B08F61");Box("Shelf object",room.transform,new Vector2(380,170-i*125),new Vector2(54,70),"FFFFFF",i==0?"bottle":i==1?"book":"lantern");Box("Shelf charm",room.transform,new Vector2(465,167-i*125),new Vector2(50,60),"FFFFFF",i==0?"charm":"stone");}
                if(controls.weather)controls.weather.interiorTint=Box("Interior Tint",room.transform,Vector2.zero,room.rectTransform.sizeDelta,"FFFFFF");
                if(controls.weather)controls.weather.interiorTint.color=Color.clear;
                if(pack==8||pack==10)BuildCharacter(room.transform,controls,signals);
                if(pack==6||pack==7||pack==10) {
                    var lamp=Box("Pendant Lamp",room.transform,new Vector2(-420,160),new Vector2(65,90),"FFFFFF","lantern");var m=lamp.gameObject.AddComponent<MotionEffect>();m.scaleAmplitude=Vector3.zero;m.angleAmplitude=3;m.frequency=.25f;motions.Add(m);
                }
                Box("Counter face",screen,new Vector2(-210,-260),new Vector2(1100,225),"5D5545");Box("Counter edge",screen,new Vector2(-210,-145),new Vector2(1120,16),"C2A67A");
                Box("Side panel",screen,new Vector2(590,-15),new Vector2(360,820),"203438");Label("Panel title",screen,"PRESENTATION LAB",new Vector2(590,363),new Vector2(320,40),22);
                var hint=Label("Hint",screen,"",new Vector2(-210,-432),new Vector2(1090,24),15,"9DB5B4");
                controls.eventLog=Label("Event log",screen,"READY / sample presentation only",new Vector2(590,-366),new Vector2(320,90),15,"9DB5B4");
                controls.motionLabel=Label("Motion mode",screen,"MOTION / FULL",new Vector2(590,-293),new Vector2(320,26),15,"B8C7AC");
                if(pack==9||pack==10)BuildObjects(screen,controls,signals,hint);
                else Label("Non-interactive counter",screen,"SPACE FOR YOUR GAME UI\nThis sample contains no trading or inventory rules.",new Vector2(-210,-260),new Vector2(960,130),23,"C2B69B",TextAnchor.MiddleCenter);
                BuildControls(screen,controls,backdrop,pack);
                if(controls.workbench) { controls.workbench.document.panel.transform.SetAsLastSibling();controls.workbench.inspection.panel.transform.SetAsLastSibling(); }
                controls.motions=motions.ToArray();
                string prefab=Generated+"/Prefabs/"+name+".prefab";if(!File.Exists(prefab))PrefabUtility.SaveAsPrefabAsset(root,prefab);
                if(!EditorSceneManager.SaveScene(scene,path))throw new IOException("Cannot save "+path);
            }
            finally { if(previous.IsValid()&&previous.isLoaded)SceneManager.SetActiveScene(previous);EditorSceneManager.CloseScene(scene,true); }
        }
        static void BuildCharacter(Transform parent,ShowcaseControls controls,PresentationSignal signals)
        {
            var body=Rect("Visitor",parent,new Vector2(130,-28),new Vector2(210,310));var c=body.gameObject.AddComponent<CharacterView>();c.body=body;c.visibility=body.gameObject.AddComponent<CanvasGroup>();c.signals=signals;
            Box("Coat",body,new Vector2(0,-70),new Vector2(215,230),"FFFFFF","body");c.face=Box("Face",body,new Vector2(0,60),new Vector2(115,150),"FFFFFF","face_neutral");Box("Hair cap",body,new Vector2(0,122),new Vector2(114,60),"423C37","disc");
            c.eyes=Box("Eyes",body,new Vector2(0,75),new Vector2(85,38),"FFFFFF","eyes_open");c.mouth=Box("Mouth",body,new Vector2(0,30),new Vector2(45,25),"FFFFFF","mouth_closed");
            c.eyesOpen=Sprite("eyes_open");c.eyesClosed=Sprite("eyes_closed");c.mouthOpen=Sprite("mouth_open");c.mouthClosed=Sprite("mouth_closed");c.expressions=new[]{Sprite("face_neutral"),Sprite("face_happy"),Sprite("face_angry"),Sprite("face_surprise")};
            // Breathing acts on the coat so entrance position is owned only by CharacterView.
            c.breathing=body.GetChild(0).gameObject.AddComponent<MotionEffect>();c.breathing.scaleAmplitude=new Vector3(.003f,.012f,0);motions.Add(c.breathing);controls.character=c;
            Label("Visitor label",parent,"THE VISITOR",new Vector2(130,-190),new Vector2(210,35),16,"D8AD68",TextAnchor.MiddleCenter);
        }
        static DropZoneView Zone(string id,Transform parent,Vector2 p,Vector2 size,bool single)
        {
            var box=Box(id,parent,p,size,"384A48","tile",true);var zone=box.gameObject.AddComponent<DropZoneView>();zone.zoneId=id;zone.singleItem=single;zone.border=box;zone.content=Rect("Content",box.transform,Vector2.zero,size-Vector2.one*8);zone.resting=box.color;
            return zone;
        }
        static void BuildObjects(Transform screen,ShowcaseControls controls,PresentationSignal signals,Text hint)
        {
            var host=Rect("Object UI Pack",screen,Vector2.zero,new Vector2(1600,900));var bench=host.gameObject.AddComponent<ObjectWorkbench>();controls.workbench=bench;bench.signals=signals;
            var table=Zone("work-surface",host,new Vector2(-210,-245),new Vector2(1080,170),false);
            var zones=new List<DropZoneView>{table};
            bench.combinationA=Zone("tool-A",host,new Vector2(-690,-88),new Vector2(112,104),true);bench.combinationB=Zone("tool-B",host,new Vector2(-560,-88),new Vector2(112,104),true);zones.Add(bench.combinationA);zones.Add(bench.combinationB);
            Label("Tool tray label",host,"A + B",new Vector2(-625,-21),new Vector2(240,26),15,"D8AD68",TextAnchor.MiddleCenter);
            Button("COMBINE A + B",host,new Vector2(-390,-88),new Vector2(190,42),bench.RequestCombination);
            var tray=Rect("Sliding Drawer",host,Vector2.zero,new Vector2(1600,900));bench.drawer=tray.gameObject.AddComponent<DrawerView>();bench.drawer.tray=tray;bench.drawer.visibility=tray.gameObject.AddComponent<CanvasGroup>();
            for(int i=0;i<6;i++){var zone=Zone("drawer-"+(i+1),tray,new Vector2(-660+i*180,-365),new Vector2(162,85),true);zones.Add(zone);Label("Slot label",zone.transform,(i+1).ToString(),new Vector2(-63,23),new Vector2(25,20),12,"9DB5B4");}
            Button("DRAWER",host,new Vector2(-155,-88),new Vector2(190,42),bench.ToggleDrawer);
            var items=new List<DraggableView>();string[] names={"key","charm","letter","bottle","coin","stone","book","gem"};
            for(int i=0;i<names.Length;i++) {
                var r=Rect(names[i],table.content,new Vector2(-455+i*128,0),new Vector2(104,104));r.gameObject.AddComponent<CanvasGroup>();var hit=r.gameObject.AddComponent<Image>();hit.color=Color.clear;hit.raycastTarget=true;
                var item=r.gameObject.AddComponent<DraggableView>();item.viewId=names[i];item.displayName=names[i].ToUpperInvariant();item.workbench=bench;item.front=Sprite(names[i]);item.back=Sprite(names[i]=="letter"?"letter_back":names[i]=="bottle"?"bottle_back":names[i]);
                item.shadow=Box("Lift Shadow",r,new Vector2(4,-5),new Vector2(96,96),"182C2C",names[i]);item.shadow.color=new Color(.05f,.09f,.09f,.5f);item.artwork=Box("Replaceable Art",r,Vector2.zero,new Vector2(96,96),"FFFFFF",names[i]);item.artwork.preserveAspect=true;
                var feedback=r.gameObject.AddComponent<FeedbackPlayer>();feedback.target=item.artwork;feedback.audioSource=r.gameObject.AddComponent<AudioSource>();feedback.audioSource.playOnAwake=false;feedback.audioSource.volume=.2f;feedback.pickupClip=Clip("pickup");feedback.successClip=Clip("confirm");feedback.failureClip=Clip("reject");item.feedback=feedback;
                var tooltip=r.gameObject.AddComponent<UiHint>();tooltip.output=hint;tooltip.message=item.displayName+" / CLICK: select | RIGHT CLICK: inspect | DRAG: move | R: rotate | F: flip";items.Add(item);
            }
            bench.zones=zones.ToArray();controls.items=items.ToArray();
            bench.dragLayer=Rect("Drag Overlay",screen,Vector2.zero,new Vector2(1600,900));
            bench.status=Label("Object status",screen,"SELECT AN OBJECT",new Vector2(590,316),new Vector2(320,42),16,"D8AD68");
            BuildInspection(screen,bench,signals);BuildDocument(screen,bench,signals);
        }
        static void BuildInspection(Transform screen,ObjectWorkbench bench,PresentationSignal signals)
        {
            var panel=Box("Inspection Modal",screen,Vector2.zero,new Vector2(1600,900),"13262C","tile",true);var view=panel.gameObject.AddComponent<InspectionView>();bench.inspection=view;view.panel=panel.gameObject;view.signals=signals;
            view.title=Label("Inspection title",panel.transform,"INSPECT",new Vector2(0,365),new Vector2(1100,45),24,"E5D3AB",TextAnchor.MiddleCenter);
            var viewport=Box("Inspection viewport",panel.transform,new Vector2(0,20),new Vector2(1000,610),"293E43");viewport.gameObject.AddComponent<RectMask2D>();view.viewport=viewport.rectTransform;
            view.artwork=Box("Art",viewport.transform,Vector2.zero,new Vector2(430,430),"FFFFFF","letter");view.artwork.preserveAspect=true;
            var lens=Box("Magnifier",viewport.transform,Vector2.zero,new Vector2(150,150),"FFFFFF","disc");var mask=lens.gameObject.AddComponent<Mask>();mask.showMaskGraphic=false;view.lens=lens.rectTransform;
            view.magnified=Box("Magnified Art",lens.transform,Vector2.zero,new Vector2(860,860),"FFFFFF","letter");view.magnified.preserveAspect=true;
            Button("CLOSE / ESC",panel.transform,new Vector2(0,-350),new Vector2(250,48),view.Close);panel.gameObject.SetActive(false);
        }
        static void BuildDocument(Transform screen,ObjectWorkbench bench,PresentationSignal signals)
        {
            var panel=Box("Document Modal",screen,Vector2.zero,new Vector2(1600,900),"13262C","tile",true);var doc=panel.gameObject.AddComponent<DocumentView>();bench.document=doc;doc.panel=panel.gameObject;doc.signals=signals;
            Box("Paper",panel.transform,Vector2.zero,new Vector2(750,700),"E5D3AB");doc.pageLabel=Label("Page",panel.transform,"FIELD NOTES",new Vector2(0,280),new Vector2(620,45),28,"594837");
            doc.body=Label("Body",panel.transform,"",new Vector2(0,20),new Vector2(620,400),24,"594837");doc.pages=new[]{"THE FIELD JOURNAL\n\nA reusable document panel. Replace these pages with your own text.\n\nMap, book and letter art can be swapped without changing the input code.","PRESENTATION ONLY\n\nA drop produces a request. The host decides whether it is accepted.\n\nThis sample uses a local demo response. It has no inventory, prices, ownership or save data.","ART REPLACEMENT\n\nKeep a consistent transparent margin and pivot for front/back sprites.\n\nEyes and mouth are separate optional images. A single sprite still supports breathing, fading and movement."};
            Button("NEXT PAGE",panel.transform,new Vector2(-150,-280),new Vector2(240,48),doc.NextPage);Button("CLOSE / ESC",panel.transform,new Vector2(150,-280),new Vector2(240,48),doc.Close);panel.gameObject.SetActive(false);
        }
        static void BuildControls(Transform screen,ShowcaseControls c,BackdropView backdrop,int pack)
        {
            float y=255;
            Action<string,UnityAction,string,UnityAction> row=(a,aa,b,bb)=>{Button(a,screen,new Vector2(502,y),new Vector2(154,42),aa);Button(b,screen,new Vector2(678,y),new Vector2(154,42),bb);y-=54;};
            if(c.workbench) {
                row("INSPECT",c.workbench.InspectSelected,"JOURNAL",c.workbench.ToggleDocument);
                row("ROTATE / R",c.workbench.RotateSelected,"FLIP / F",c.workbench.FlipSelected);
                row("SUCCESS",c.DemoSuccess,"FAILURE",c.DemoFailure);
                row("USE TOOL",c.DemoTool,"REJECT DROP",c.workbench.RejectNext);
            }
            if(c.weather) { row("NEXT WEATHER",c.NextWeather,"SOUND ON/OFF",c.weather.ToggleSound);c.profileLabel=Label("Weather profile",screen,"02_RainyAfternoon",new Vector2(590,y+12),new Vector2(320,24),14,"9DB5B4");y-=25; }
            if(c.character) { row("EXPRESSION",c.character.NextExpression,"TALK ON/OFF",c.character.ToggleSpeaking);row("ENTER",c.character.Enter,"EXIT",c.character.Exit); }
            if(c.walkers)row("CUE WALKER",c.walkers.DemoCue,"AMBIENT NPC",c.walkers.ToggleAmbient);
            if(c.parallax)row("PARALLAX",c.parallax.TogglePointer,"BACKGROUND",backdrop.Next);
            else if(pack==7)row("BACKGROUND",backdrop.Next,"REDUCE MOTION",c.ToggleMotion);
            // A fixed control remains reachable even when all feature rows are present.
            Button("REDUCED MOTION",screen,new Vector2(590,-248),new Vector2(320,36),c.ToggleMotion);
        }
        static void BuildLighting()
        {
            string path=Generated+"/Scenes/07B_UrpLighting.unity";if(File.Exists(path))return;
            var previous=SceneManager.GetActiveScene();var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);SceneManager.SetActiveScene(scene);
            try {
                var root=new GameObject("ArtTest_URP_Lighting");var signals=root.AddComponent<PresentationSignal>();var controller=root.AddComponent<LayerLightView>();controller.signals=signals;
                controller.timeColors.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(C("7288B5"),1)},new[]{new GradientAlphaKey(1,0),new GradientAlphaKey(1,1)});
                var camera=new GameObject("Preview Camera",typeof(Camera),typeof(AudioListener));camera.transform.SetParent(root.transform);camera.transform.position=new Vector3(0,0,-10);var cam=camera.GetComponent<Camera>();cam.orthographic=true;cam.orthographicSize=5.625f;cam.backgroundColor=C("14262F");cam.clearFlags=CameraClearFlags.SolidColor;
                var material=AssetDatabase.LoadAssetAtPath<Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Lit-Default.mat");if(!material)throw new InvalidOperationException("URP Sprite-Lit-Default material is unavailable.");
                Action<string,Vector2,Vector2,int> art=(id,p,s,order)=>{var go=new GameObject(id,typeof(SpriteRenderer));go.transform.SetParent(root.transform);go.transform.localPosition=new Vector3(p.x,p.y,0);go.transform.localScale=new Vector3(s.x,s.y,1);var sr=go.GetComponent<SpriteRenderer>();sr.sprite=Sprite(id);sr.sharedMaterial=material;sr.sortingOrder=order;};
                art("city_day",new Vector2(0,1),new Vector2(3.8f,2.3f),0);art("tile",new Vector2(0,-3.5f),new Vector2(16,1.7f),1);
                art("body",new Vector2(1.8f,-1.3f),new Vector2(2.4f,2.8f),2);art("face_neutral",new Vector2(1.8f,.9f),new Vector2(1.1f,1.35f),3);art("eyes_open",new Vector2(1.8f,1),new Vector2(.8f,.4f),4);
                string[] ids={"key","charm","bottle","book","lantern"};for(int i=0;i<ids.Length;i++)art(ids[i],new Vector2(-6+i*2.7f,-2.6f),new Vector2(1.2f,1.2f),5);
                var global=new GameObject("Global Light",typeof(Light2D));global.transform.SetParent(root.transform);controller.ambient=global.GetComponent<Light2D>();controller.ambient.lightType=Light2D.LightType.Global;
                var lamp=new GameObject("Warm Lamp",typeof(Light2D));lamp.transform.SetParent(root.transform);lamp.transform.localPosition=new Vector3(4.8f,-1.5f,0);controller.lamp=lamp.GetComponent<Light2D>();controller.lamp.lightType=Light2D.LightType.Point;controller.lamp.color=C("FFC775");controller.lamp.pointLightOuterRadius=4;controller.lamp.pointLightInnerRadius=.5f;
                var ui=new GameObject("Lighting Controls",typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));ui.transform.SetParent(root.transform);ui.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;var scaler=ui.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1600,900);scaler.matchWidthOrHeight=.5f;
                Label("Title",ui.transform,"URP 2D / LIGHTING EXTENSION",new Vector2(0,380),new Vector2(1400,70),30,"E5D3AB",TextAnchor.MiddleCenter);
                Button("DAY",ui.transform,new Vector2(-240,-370),new Vector2(200,48),controller.Day);Button("NIGHT",ui.transform,new Vector2(0,-370),new Vector2(200,48),controller.Night);Button("FLICKER",ui.transform,new Vector2(240,-370),new Vector2(200,48),controller.ToggleFlicker);
                var input=new GameObject("Preview Input",typeof(EventSystem),typeof(InputSystemUIInputModule));input.transform.SetParent(root.transform);input.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
                string prefab=Generated+"/Prefabs/07B_UrpLighting.prefab";if(!File.Exists(prefab))PrefabUtility.SaveAsPrefabAsset(root,prefab);
                if(!EditorSceneManager.SaveScene(scene,path))throw new IOException("Cannot save lighting sample.");
            }
            finally { if(previous.IsValid()&&previous.isLoaded)SceneManager.SetActiveScene(previous);EditorSceneManager.CloseScene(scene,true); }
        }
    }
}
