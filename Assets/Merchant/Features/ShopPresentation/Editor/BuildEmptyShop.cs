using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace LastForge.P1.Editor
{
    public static class BuildEmptyShop
    {
        public const string ScenePath = "Assets/Merchant/Scenes/Shop/P1_EmptyShop.unity";
        const string ArtRoot = "Assets/Merchant/Art/MerchantUI/";
        static readonly string[] LayerNames = {"Sky","Far","Street","Walkers","WeatherOutside","Window","Customer","Counter","Items","Effects","UI"};
        static Sprite square, circle;
        static Transform root;
        static Font font;
        static Color C(string hex) { ColorUtility.TryParseHtmlString("#" + hex, out var c); return c; }

        [MenuItem("Tools/Last Forge/P1/Create Empty Shop")]
        public static void Build()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit PlayMode before building P1.");
            for (int i=0; i<UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
                if (UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).isDirty) throw new InvalidOperationException("Save current scene before building P1.");
            Directory.CreateDirectory("Assets/Merchant/Scenes/Shop");
            Directory.CreateDirectory("Assets/Merchant/Art/Shop");
            EnsureLayers();
            square = Primitive("Square", false); circle = Primitive("Disc", true);
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            root = new GameObject("P1_EmptyShop").transform;
            var cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener), typeof(P1CameraFraming));
            cameraObject.tag = "MainCamera";
            cameraObject.transform.position = new Vector3(0,0,-10);
            var camera = cameraObject.GetComponent<Camera>();
            camera.orthographic=true; camera.orthographicSize=5.4f;
            camera.clearFlags=CameraClearFlags.SolidColor; camera.backgroundColor=C("151A19");
            var profile=root.gameObject.AddComponent<Shop2D.M10_SceneTemplate.SceneProfile>();
            profile.sky=camera.backgroundColor; profile.weather=0; profile.night=false; profile.crowd=0;
            profile.Apply();
            foreach(var layer in LayerNames) new GameObject(layer).transform.SetParent(root,false);

            // The outdoor picture is made from replaceable sprites, clipped by one window mask.
            Rect("Room Backdrop","Sky",0,0,19.2f,10.8f,"302D28",0);
            Rect("Window Sky","Far",0,1.3f,12.5f,5.0f,"879E96",0,true);
            Rect("Horizon Haze","Far",0,0.6f,13,1.3f,"6F8782",1,true);
            Disc("Afternoon Sun","Far",3.8f,2.8f,.68f,"D8D1A5",2,true);
            for(int i=0;i<9;i++) Building(-6.4f+i*1.65f,.15f+(i%3)*.2f,1.7f,1.7f+(i%3)*.45f,i,true);
            Rect("Street Road","Street",0,-.85f,13,1.25f,"5A6660",0,true);
            Rect("Street Curb","Street",0,-.53f,13,.10f,"A2A590",1,true);
            for(int i=0;i<14;i++) Rect("Paving Joint "+i,"Street",-6.5f+i,-1.0f,.025f,.8f,"718078",2,true,17);
            var far=root.Find("Far").gameObject.AddComponent<Shop2D.M06_LayerEnvironment.LayerMotion>();
            far.amount=Vector2.zero; far.drift=Vector2.zero;

            // Static joinery and furnishings only. Weather / walkers / trade come after P1 review.
            Rect("Wall Left","Window",-7.92f,1.4f,3.35f,6.9f,"3D3C32",0);
            Rect("Wall Right","Window",7.92f,1.4f,3.35f,6.9f,"3D3C32",0);
            for(int side=-1;side<=1;side+=2) {
                for(int row=0;row<8;row++) Rect("Wall Joint "+side+" "+row,"Window",side*7.95f,-1.3f+row*.7f,3.1f,.025f,"4B493B",1);
                Rect("Outer Post "+side,"Window",side*9.1f,1.3f,.32f,7.8f,"201F1B",5);
                Rect("Window Post "+side,"Window",side*6.25f,1.3f,.28f,5.15f,"28271F",6);
                Rect("Post Highlight "+side,"Window",side*6.17f,1.3f,.045f,4.9f,"8A7650",7);
            }
            Rect("Window Lintel","Window",0,3.85f,12.8f,.34f,"25261F",6);
            Rect("Lintel Brass","Window",0,3.68f,12.5f,.035f,"B29C68",7);
            Rect("Window Sill","Window",0,-1.3f,12.8f,.26f,"211F1A",6);
            Rect("Sill Top","Window",0,-1.16f,12.7f,.065f,"A08B5A",7);
            foreach(float x in new[]{-3.12f,0f,3.12f}) {
                Rect("Window Mullion "+x,"Window",x,1.3f,.115f,4.8f,"3A392B",7);
                Rect("Mullion Light "+x,"Window",x+.03f,1.3f,.025f,4.75f,"9D8D60",8);
            }
            Rect("Window Crossbar","Window",0,1.15f,12.4f,.12f,"3A392B",7);
            Rect("Ceiling Beam","Window",0,4.42f,19.2f,.65f,"24231F",9);
            Rect("Beam Lower Edge","Window",0,4.08f,19.2f,.07f,"66573D",10);

            Shelf(); Cabinet();
            // Reserved anchors remain empty, visible in the hierarchy for later content wiring.
            Anchor("CustomerAnchor","Customer",1.35f,-.65f);
            Anchor("TradeAnchor","Items",1.35f,-1.85f);
            Anchor("DocumentAnchor","Items",6.15f,-2.05f);

            Rect("Counter Front","Counter",0,-3.55f,19.2f,2.8f,"34291F",0);
            Rect("Counter Top","Counter",0,-1.98f,19.2f,1.55f,"806342",2);
            Rect("Counter Back Rim","Counter",0,-1.22f,19.2f,.11f,"B39561",3);
            Rect("Counter Front Rim","Counter",0,-2.72f,19.2f,.20f,"211E19",5);
            Rect("Counter Edge Inlay","Counter",0,-2.84f,19.2f,.035f,"B29C68",6);
            for(int i=0;i<8;i++) Rect("Top Grain "+i,"Counter",0,-1.35f-i*.18f,19.2f,.018f,i%2==0?"94754E":"72583D",3);
            foreach(float x in new[]{-7.2f,-2.4f,2.4f,7.2f}) {
                Rect("Counter Panel "+x,"Counter",x,-3.8f,4.55f,1.4f,"443326",2);
                Rect("Panel Inset "+x,"Counter",x,-3.8f,4.25f,1.12f,"3A2C22",3);
                Disc("Brass Pin "+x,"Counter",x,-3.35f,.06f,"AB9059",4);
            }
            Rect("Ledger Shadow","Items",-6.6f,-2.15f,1.5f,.65f,"493C2C",0);
            Picture("Ledger Book","Items",-6.65f,-1.95f,1.05f,1.48f,"book_cover",3,-9);
            Picture("Folded Document","Items",6.55f,-2.0f,1.05f,1.35f,"paper_folded",3,12);
            Picture("Counter Tray","Items",-3.95f,-2.0f,1.7f,1.04f,"slot_normal",1,0);
            Rect("Trade Mat","Items",1.15f,-2.0f,4.7f,1.0f,"41483C",0);
            Rect("Trade Mat Border Top","Items",1.15f,-1.51f,4.6f,.025f,"9F996F",1);
            Rect("Trade Mat Border Bottom","Items",1.15f,-2.49f,4.6f,.025f,"9F996F",1);
            var maskObj=new GameObject("Window Opening Mask",typeof(SpriteMask)); maskObj.transform.SetParent(root.Find("Window"),false);
            maskObj.transform.localPosition=new Vector3(0,1.3f,0); maskObj.transform.localScale=new Vector3(12.35f,4.7f,1);
            maskObj.GetComponent<SpriteMask>().sprite=square;
            BuildUI(camera);
            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(scene,ScenePath);
            Selection.activeGameObject=root.gameObject;
            Debug.Log("P1 empty shop saved: "+ScenePath);
        }

        static void EnsureLayers()
        {
            var tags=new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers=tags.FindProperty("m_SortingLayers");
            foreach(var name in LayerNames) {
                bool exists=false;
                for(int i=0;i<layers.arraySize;i++) if(layers.GetArrayElementAtIndex(i).FindPropertyRelative("name").stringValue==name) exists=true;
                if(exists) continue;
                int index=layers.arraySize; layers.InsertArrayElementAtIndex(index);
                var entry=layers.GetArrayElementAtIndex(index); entry.FindPropertyRelative("name").stringValue=name;
                entry.FindPropertyRelative("uniqueID").longValue=unchecked((uint)Guid.NewGuid().GetHashCode());
                entry.FindPropertyRelative("locked").boolValue=false;
            }
            tags.ApplyModifiedPropertiesWithoutUndo();
        }
        static Sprite Primitive(string name,bool disc)
        {
            string path="Assets/Merchant/Art/Shop/"+name+".asset";
            var existing=AssetDatabase.LoadAssetAtPath<Sprite>(path); if(existing) return existing;
            int n=disc?64:4; var texture=new Texture2D(n,n,TextureFormat.RGBA32,false); texture.name=name+"Texture";
            for(int y=0;y<n;y++) for(int x=0;x<n;x++) {
                float d=Vector2.Distance(new Vector2(x+.5f,y+.5f),new Vector2(n*.5f,n*.5f));
                texture.SetPixel(x,y,new Color(1,1,1,disc?Mathf.Clamp01(n*.5f-d):1));
            }
            texture.Apply(); texture.wrapMode=TextureWrapMode.Clamp;
            AssetDatabase.CreateAsset(texture,"Assets/Merchant/Art/Shop/"+name+"Texture.asset");
            var sprite=Sprite.Create(texture,new Rect(0,0,n,n),new Vector2(.5f,.5f),n,0,SpriteMeshType.FullRect); sprite.name=name;
            AssetDatabase.CreateAsset(sprite,path); return sprite;
        }
        static SpriteRenderer Rect(string name,string layer,float x,float y,float w,float h,string color,int order,bool clipped=false,float angle=0)
        {
            var go=new GameObject(name,typeof(SpriteRenderer)); go.transform.SetParent(root.Find(layer),false);
            go.transform.localPosition=new Vector3(x,y,0); go.transform.localRotation=Quaternion.Euler(0,0,angle);
            var r=go.GetComponent<SpriteRenderer>(); r.sprite=square; r.drawMode=SpriteDrawMode.Sliced; r.size=new Vector2(w,h);
            r.color=C(color); r.sortingLayerName=layer; r.sortingOrder=order;
            if(clipped) r.maskInteraction=SpriteMaskInteraction.VisibleInsideMask; return r;
        }
        static void Disc(string name,string layer,float x,float y,float diameter,string color,int order,bool clipped=false)
        { var r=Rect(name,layer,x,y,diameter,diameter,color,order,clipped); r.sprite=circle; }
        static void Anchor(string name,string layer,float x,float y)
        { var go=new GameObject(name); go.transform.SetParent(root.Find(layer),false);go.transform.localPosition=new Vector3(x,y,0); }
        static void Picture(string name,string layer,float x,float y,float w,float h,string art,int order,float angle)
        { var r=Rect(name,layer,x,y,w,h,"FFFFFF",order,false,angle); r.sprite=AssetDatabase.LoadAssetAtPath<Sprite>(ArtRoot+art+".png"); }
        static void Building(float x,float baseline,float w,float h,int i,bool far)
        {
            string tint=new[]{"556C68","607974","71847A"}[i%3];
            var r=Rect("Town House "+i,"Far",x,baseline+h*.5f-.5f,w,h,tint,3,true);
            Rect("Roof "+i,"Far",x,baseline+h-.45f,w+.16f,.18f,"465D59",4,true);
            Rect("Chimney "+i,"Far",x+.35f,baseline+h-.12f,.17f,.6f,tint,3,true);
            for(int j=0;j<2;j++) for(int k=0;k<2;k++) Rect("Town Window "+i+" "+j+" "+k,"Far",x-.35f+j*.7f,baseline+.2f+k*.65f,.25f,.35f,"B8B894",4,true);
        }
        static void Shelf()
        {
            Rect("Bookshelf Back","Window",-7.75f,.8f,2.15f,3.9f,"242822",3);
            for(int row=0;row<3;row++) {
                float y=-.5f+row*1.12f;
                for(int i=0;i<5;i++) {
                    float height=.6f+(i%3)*.12f;
                    Rect("Shelf Book "+row+" "+i,"Window",-8.48f+i*.36f,y+height*.5f,.24f,height,new[]{"79734F","8B7250","5F7163","9D8355","6A5D45"}[i],4);
                    Rect("Book Band "+row+" "+i,"Window",-8.48f+i*.36f,y+.18f,.24f,.04f,"B7A878",5);
                }
                Rect("Shelf Board "+row,"Window",-7.75f,y-.08f,2.3f,.14f,"806745",6);
            }
            Rect("Shelf Top","Window",-7.75f,2.84f,2.35f,.18f,"8F754C",6);
        }
        static void Cabinet()
        {
            Rect("Drawer Cabinet","Window",7.7f,-.1f,2.18f,2.0f,"292923",3);
            for(int i=0;i<3;i++) {
                Rect("Drawer Face "+i,"Window",7.7f,.5f-i*.6f,1.95f,.47f,"65543B",4);
                Rect("Drawer Inset "+i,"Window",7.7f,.5f-i*.6f,1.7f,.32f,"574831",5);
                Rect("Drawer Handle "+i,"Window",7.7f,.5f-i*.6f,.36f,.055f,"BDA064",6);
            }
            Rect("Cabinet Top","Window",7.7f,1.0f,2.36f,.16f,"9A7D4E",6);
            Rect("Lantern Stand","Window",7.7f,1.35f,.12f,.6f,"B29A64",7);
            Disc("Lantern Globe","Window",7.7f,1.98f,.63f,"DDCA89",7);
            Rect("Lantern Cap","Window",7.7f,2.28f,.55f,.10f,"37382C",8);
            Rect("Lantern Foot","Window",7.7f,1.64f,.65f,.10f,"37382C",8);
        }
        static void BuildUI(Camera camera)
        {
            var canvasObj=new GameObject("Shop Canvas",typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            canvasObj.transform.SetParent(root.Find("UI"),false);
            var canvas=canvasObj.GetComponent<Canvas>(); canvas.renderMode=RenderMode.ScreenSpaceCamera; canvas.worldCamera=camera; canvas.planeDistance=1;
            canvas.sortingLayerName="UI"; canvas.sortingOrder=100;
            var scaler=canvasObj.GetComponent<CanvasScaler>(); scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(1920,1080); scaler.matchWidthOrHeight=.5f;
            var header=Panel("Header",canvasObj.transform,new Vector2(0,1),new Vector2(0,0),new Vector2(1920,104),null,"191F1C");
            Label("Title",header,"THE LAST FORGE",new Vector2(340,65),new Vector2(570,50),36,"E9D8AB",TextAnchor.MiddleLeft);
            Label("Subtitle",header,"BLACKCOAL STREET   /   MERCHANT'S QUARTERS",new Vector2(340,28),new Vector2(570,24),15,"9B9E8B",TextAnchor.MiddleLeft);
            Label("Phase",header,"01   /   EMPTY SHOP",new Vector2(1620,61),new Vector2(420,40),23,"D3C593",TextAnchor.MiddleRight);
            Label("Status",header,"LAYOUT PREVIEW",new Vector2(1620,26),new Vector2(420,20),14,"9B9E8B",TextAnchor.MiddleRight);
            Panel("Header Rule",canvasObj.transform,new Vector2(0,1),new Vector2(0,-104),new Vector2(1920,2),null,"9D8757");
            var footer=Panel("Footer",canvasObj.transform,new Vector2(0,0),Vector2.zero,new Vector2(1920,110),null,"181E1A");
            Label("Review Note",footer,"THE SHOP IS READY TO BE FURNISHED.",new Vector2(340,67),new Vector2(570,28),20,"D8CAA4",TextAnchor.MiddleLeft);
            Label("Review Detail",footer,"Layout only  /  interactions and trade arrive in later stages",new Vector2(340,38),new Vector2(570,24),15,"959E8B",TextAnchor.MiddleLeft);
            Badge(footer,"LEDGER",1120); Badge(footer,"DOCUMENTS",1380); Badge(footer,"STORAGE",1640);
            Panel("Footer Rule",canvasObj.transform,Vector2.zero,new Vector2(0,110),new Vector2(1920,2),null,"9D8757");
            var eventSystem=new GameObject("EventSystem",typeof(EventSystem),typeof(InputSystemUIInputModule)); eventSystem.transform.SetParent(root.Find("UI"),false);
        }
        static RectTransform Panel(string name,Transform parent,Vector2 anchor,Vector2 pos,Vector2 size,Sprite sprite,string tint)
        {
            var go=new GameObject(name,typeof(RectTransform),typeof(Image)); go.transform.SetParent(parent,false);
            var r=go.GetComponent<RectTransform>(); r.anchorMin=r.anchorMax=anchor; r.pivot=anchor; r.anchoredPosition=pos; r.sizeDelta=size;
            var image=go.GetComponent<Image>(); image.sprite=sprite; image.color=C(tint); image.raycastTarget=false;
            if(sprite) image.type=Image.Type.Sliced; return r;
        }
        static void Label(string name,Transform parent,string text,Vector2 pos,Vector2 size,int fontsize,string tint,TextAnchor align)
        {
            var go=new GameObject(name,typeof(RectTransform),typeof(Text)); go.transform.SetParent(parent,false);
            var r=go.GetComponent<RectTransform>();r.anchorMin=r.anchorMax=Vector2.zero;r.anchoredPosition=pos;r.sizeDelta=size;
            var t=go.GetComponent<Text>();t.font=font;t.text=text;t.fontSize=fontsize;t.color=C(tint);t.alignment=align;t.raycastTarget=false;
        }
        static void Badge(Transform parent,string label,float x)
        {
            var r=Panel(label+" Slot",parent,Vector2.zero,new Vector2(x-110,27),new Vector2(220,56),AssetDatabase.LoadAssetAtPath<Sprite>(ArtRoot+"button_normal.png"),"CCBE95");
            Label(label,r,label,new Vector2(110,28),new Vector2(205,45),18,"E5D7B3",TextAnchor.MiddleCenter);
        }
    }
}
