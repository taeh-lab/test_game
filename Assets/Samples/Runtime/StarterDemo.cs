using System;
using System.IO;
using System.Collections.Generic;
using StarterKit.Data;
using StarterKit.Preferences;
using StarterKit.Features.Inventory.UI;
using StarterKit.Features.ObjectManipulation;
using StarterKit.Features.ObjectComposition;
using StarterKit.Features.Overlays;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace StarterKit.Sample
{
    public interface IExamplePurchase { long Balance {get;} string Buy(); }

    [RequireComponent(typeof(Camera))]
    public sealed class StarterDemo : MonoBehaviour, IInventoryVisualResolver
    {
        [SerializeField] int mode = 0;
        ScriptableObject optional;
        Catalog data;
        DemoSession game;
        Expedition State => game.State;
        readonly LogicalClock clock=new LogicalClock();
        readonly List<Action> translate=new List<Action>();
        readonly Color surface=new Color(.09f,.14f,.21f), mint=new Color(.36f,.91f,.76f);
        RectTransform root;
        Text log, detail, timer, itemLabel;
        InventoryWidget widget;
        InventoryDragSession drag;
        PlayerOptions options;
        AudioChannels channels;
        float angle;
        AudioClip tone;
        Font font;
        string locale => options.Locale;
        int cursor;
        Catalog.Entry Current => data.Entries[cursor];
        string T(string key)=>data.Text(key,locale);

        string PathName => System.IO.Path.Combine(Application.persistentDataPath,"StarterDemo-v1");
        GameObject gem;
        Mesh mesh;
        Material material;
        Camera view;
        RectTransform preview;

        void Start()
        {
            data=new Catalog(Resources.Load<TextAsset>("Starter/items").text,Resources.Load<TextAsset>("Starter/labels").text);
            game=new DemoSession(data,PathName);
            options=new PlayerOptions("starter.demo.v1","en");
            view=GetComponent<Camera>(); view.backgroundColor=new Color(.035f,.061f,.105f);
            font=Font.CreateDynamicFontFromOSFont(new[]{"Malgun Gothic","Apple SD Gothic Neo","Noto Sans CJK KR","Arial"},18);
            if(!font) font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            channels=new AudioChannels(options,gameObject.AddComponent<AudioSource>(),gameObject.AddComponent<AudioSource>());
            tone=AudioClip.Create("Confirm",4410,1,44100,false);
            var samples=new float[4410];
            for(int i=0;i<samples.Length;i++) samples[i]=.15f*Mathf.Sin(i*.094f)*Mathf.Exp(-i/900f);
            tone.SetData(samples,0);
            var canvas=new GameObject("Starter",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            root=(RectTransform)canvas.transform;
            canvas.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;
            var scaler=canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(1200,720);
            scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
            var events=new GameObject("Input",typeof(EventSystem),typeof(InputSystemUIInputModule));
            var module=events.GetComponent<InputSystemUIInputModule>();
            if(module.actionsAsset==null) module.AssignDefaultActions();
            Build();
            Refresh();
            var result=game.Files.Load();
            if(result.Success) Refresh();
            log.text=result.Code=="not_found"?"Ready":result.Code;
        }

        RectTransform Panel(string name,float x,float y,float w,float h,Color color)
        {
            var rect=InventoryWidget.Rect(name,root,new Vector2(x,y),new Vector2(w,h));
            rect.gameObject.AddComponent<Image>().color=color;
            return rect;
        }
        Text Label(string text,float x,float y,float w,int size,Transform parent=null)
        {
            var r=InventoryWidget.Rect("Label",parent?parent:root,new Vector2(x,y),new Vector2(w,42));
            var t=r.gameObject.AddComponent<Text>(); t.font=font; t.fontSize=size;
            t.text=text; t.alignment=TextAnchor.MiddleCenter; t.raycastTarget=false;
            t.resizeTextForBestFit=true;t.resizeTextMinSize=10;t.resizeTextMaxSize=size;
            return t;
        }
        Button ButtonAt(Func<string> caption,float x,float y,float width,Action action,bool primary=false)
        {
            var r=Panel("Action",x,y,width,44,primary?mint:surface);
            var button=r.gameObject.AddComponent<Button>();button.targetGraphic=r.GetComponent<Image>();
            var label=Label("",0,0,width-8,17,r);
            if(primary)label.color=new Color(.035f,.095f,.13f);
            translate.Add(()=>label.text=caption());
            button.onClick.AddListener(()=>{
                if(drag.Active) return;
                action(); channels.Play(tone);
                foreach(var update in translate) update();
            });
            return button;
        }
        void Build()
        {
            drag=root.gameObject.AddComponent<InventoryDragSession>(); drag.dragRoot=root;
            Label("STUDIO   /   STARTER KIT     01",-380,304,360,22).color=mint;
            string[] scenes={"StarterDemo","Demo2D","Demo3D"};
            for(int i=0;i<3;i++)
            {
                int n=i;
                if(!Application.CanStreamedLevelBeLoaded(scenes[n])) continue;
                ButtonAt(()=>n==0?"Workbench":n==1?"2D":"3D",145+110*n,304,104,
                    ()=>SceneManager.LoadScene(scenes[n]),mode==n);
            }
            ButtonAt(()=>locale.ToUpperInvariant(),494,304,104,Language);
            Panel("Rule",0,262,1100,2,surface);
            Label("01     /     COLLECTION",-330,220,360,16).color=mint;
            itemLabel=Label("",-330,163,350,30);
            preview=InventoryWidget.Rect("World anchor",root,new Vector2(-330,42),new Vector2(160,160));
            BuildGem();
            ButtonAt(()=>T("next"),-425,-98,174,()=>{cursor=(cursor+1)%data.Entries.Count; Refresh();});
            ButtonAt(()=>T("take"),-235,-98,174,()=>Collect(false),true);
            ButtonAt(()=>T("claim"),-425,-153,174,()=>Collect(true));
            ButtonAt(()=>T("boost"),-235,-153,174,()=>log.text=State.Effects.Register("boost","demo","player").Code);
            timer=Label("",-330,-202,390,16);
            var window=Panel("Inventory",242,50,594,388,surface);
            var overlay=window.gameObject.AddComponent<OpenableOverlay>();
            overlay.bringToFront=false;
            var area=InventoryWidget.Rect("Grid",window,Vector2.zero,Vector2.one);
            widget=area.gameObject.AddComponent<InventoryWidget>();
            widget.dragSession=drag; widget.style.cellSize=70; widget.style.minimumWidth=490;
            var close=ButtonAt(()=>"×",510,213,42,overlay.Close);
            close.transform.SetParent(window,false);
            ((RectTransform)close.transform).anchoredPosition=new Vector2(268,163);
            var open=Panel("Reopen",35,-180,130,44,surface);
            var openLabel=Label("",0,0,120,17,open);
            translate.Add(()=>openLabel.text=T("bag"));
            var input=open.gameObject.AddComponent<ManipulableObject>();
            input.Bind("inventory",root.gameObject.AddComponent<ManipulationContext>());
            open.gameObject.AddComponent<OverlayClickBinding>().Bind(input,overlay);
            ButtonAt(()=>T("remove"),209,-180,192,()=>{log.text=State.Remove(widget.Selected);Refresh();});
            var module=mode==0 ? Resources.Load<ScriptableObject>("Starter/PurchaseExample") : null;
            if(module) optional=Instantiate(module);
            var purchase=optional as IExamplePurchase;
            if(purchase!=null)ButtonAt(()=>T("buy")+"   /   "+purchase.Balance+" C",429,-180,218,()=>log.text=purchase.Buy());
            detail=Label("",255,-224,600,14);
            Panel("Rule",0,-250,1100,2,surface);
            ButtonAt(()=>T("save"),-497,-292,110,()=>log.text=game.Files.Save().Code,true);
            ButtonAt(()=>T("load"),-377,-292,110,()=>{log.text=game.Files.Load().Code; Refresh();});
            ButtonAt(()=>T("recover"),-225,-292,174,()=>{var r=game.Files.Recover();log.text=r.Success?"Load required":r.Code;});
            ButtonAt(()=>T(clock.Paused?"play":"pause"),-68,-292,118,()=>clock.Paused=!clock.Paused);
            ButtonAt(()=>clock.Speed+"x",38,-292,68,()=>clock.Speed=clock.Speed==1?2:1);
            ButtonAt(()=>T("volume")+" "+Mathf.RoundToInt(options.Volume*100)+"%",165,-292,164,()=>{
                options.Set(locale,options.Volume>=1?0:options.Volume+.25f);
            });
            log=Label("",403,-292,282,17); log.color=mint;
        }
        void Language()
        {
            int i=0;while(i<data.Languages.Count && data.Languages[i]!=locale)i++;
            options.Set(data.Languages[(i+1)%data.Languages.Count],options.Volume);Refresh();
        }
        void Collect(bool once){log.text=State.Collect(data,Current.Id,once); Refresh();}
        void Refresh()
        {
            foreach(var update in translate) update();
            widget.displayFont=font;widget.title=T("bag");widget.Bind(State.Bag,State.Bag,this);
            itemLabel.text=T(Current.NameKey);
            ColorGem(Tint(Current.View));
        }
        static Color Tint(string key)=>key=="jade"?new Color(.14f,.81f,.62f):
            key=="cobalt"?new Color(.3f,.53f,1):new Color(1,.64f,.18f);
        public InventoryVisual Resolve(string key)
        {
            if(!State.Items.Find(key,out var item))return new InventoryVisual("?",null,Color.gray);
            var def=data[item.DefinitionId];
            return new InventoryVisual(T(def.NameKey),null,Tint(def.View)*new Color(.62f,.62f,.62f,1));
        }
        void Update()
        {
            if(!widget || !gem)return;
            double dt=clock.Step(Time.unscaledDeltaTime);
            if(dt>0 && State.Remaining>0)State.Effects.Advance(dt);
            angle=(angle+(float)(dt*State.Speed*36))%360;
            timer.text="SPEED  "+State.Speed+"x     /     BOOST    "+State.Remaining.ToString("0.0")+" s     /     "+(clock.Paused?"HOLD":"LIVE");
            detail.text=State.Items.Find(widget.Selected,out var sel)?sel.OwnerId+"    /    "+sel.Id:
                "SLOTS    "+State.Bag.OccupiedSlots+" / 15       •       REV    "+State.Items.Version;
            UpdateGem();
        }
        void OnDestroy()
        {
            channels?.Dispose();
            if(optional)Destroy(optional);
            if(mesh)Destroy(mesh);
            if(material)Destroy(material);
            if(tone)Destroy(tone);
        }
        void BuildGem()
        {
            gem=new GameObject("Collectible",typeof(MeshFilter),typeof(MeshRenderer));
            mesh=new Mesh(); var vertices=new List<Vector3>();var triangles=new List<int>();
            Vector3 Ring(int i)=>new Vector3(Mathf.Cos(i*Mathf.PI/3),Mathf.Sin(i*Mathf.PI/3),0);
            for(int i=0;i<6;i++)
            {
                vertices.Add(new Vector3(0,0,-.78f));vertices.Add(Ring(i+1));vertices.Add(Ring(i));
                vertices.Add(new Vector3(0,0,.78f));vertices.Add(Ring(i));vertices.Add(Ring(i+1));
            }
            for(int i=0;i<vertices.Count;i++)triangles.Add(i);
            mesh.SetVertices(vertices);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();
            gem.GetComponent<MeshFilter>().sharedMesh=mesh;
            material=new Material(Shader.Find("Sprites/Default"));
            gem.GetComponent<MeshRenderer>().sharedMaterial=material;
            if(mode==2)gem.AddComponent<MeshCollider>().sharedMesh=mesh;
            else gem.AddComponent<PolygonCollider2D>().points=new[]{(Vector2)Ring(0),(Vector2)Ring(1),(Vector2)Ring(2),(Vector2)Ring(3),(Vector2)Ring(4),(Vector2)Ring(5)};
        }
        void ColorGem(Color tint)
        {
            var colors=new Color[36];
            for(int i=0;i<36;i++) colors[i]=Color.Lerp(tint*.48f,Color.white,.07f+((i/6)*5%6)*.095f);
            for(int i=0;i<36;i++) {colors[i].a=1;if(i%3==0)colors[i]=Color.Lerp(tint,Color.white,.32f);}
            mesh.colors=colors;
        }
        void UpdateGem()
        {
            var screen=RectTransformUtility.WorldToScreenPoint(null,preview.position);
            var position=view.ScreenToWorldPoint(new Vector3(screen.x,screen.y,10));
            position.z=0;
            gem.transform.position=position;
            gem.transform.localScale=Vector3.one*(view.ScreenToWorldPoint(new Vector3(screen.x+76*root.GetComponent<Canvas>().scaleFactor,screen.y,10)).x-position.x);
            gem.transform.rotation=mode==2?Quaternion.Euler(20,angle,15):Quaternion.Euler(0,0,30);
            var mouse=UnityEngine.InputSystem.Mouse.current;
            if(mouse==null||!mouse.leftButton.wasPressedThisFrame||drag.Active)return;
            Vector2 point=mouse.position.ReadValue();
            bool hit=mode==2?Physics.Raycast(view.ScreenPointToRay(point),out var h)&&h.collider.gameObject==gem:
                gem.GetComponent<PolygonCollider2D>().OverlapPoint(view.ScreenToWorldPoint(new Vector3(point.x,point.y,10)));
            if(hit)Collect(false);
        }
    }
}
