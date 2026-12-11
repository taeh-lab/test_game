using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Rendering.Universal;
using Shop2D.M07_WeatherAtmosphere;
using Shop2D.M08_CharacterMotion;

namespace LastForge.P2.Editor
{
    public static class BuildAtmosphere
    {
        public const string ScenePath="Assets/Merchant/Scenes/Atmosphere/P2_Atmosphere.unity";
        static Sprite square,disc;
        static Transform root;
        static Material particleMaterial,fogMaterial;
        static Color C(string hex){ColorUtility.TryParseHtmlString("#"+hex,out var c);return c;}
        [MenuItem("Tools/Last Forge/P2/Create Atmosphere Scene")]
        public static void Build()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Exit PlayMode first.");
            for(int i=0;i<UnityEngine.SceneManagement.SceneManager.sceneCount;i++)if(UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).isDirty)throw new InvalidOperationException("Save current changes first.");
            Directory.CreateDirectory("Assets/Merchant/Scenes/Atmosphere");Directory.CreateDirectory("Assets/Merchant/Art/WeatherMaterials");
            var scene=EditorSceneManager.OpenScene("Assets/Merchant/Scenes/Shop/P1_EmptyShop.unity");
            EditorSceneManager.SaveScene(scene,ScenePath);
            square=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Merchant/Art/Shop/Square.asset");
            disc=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Merchant/Art/Shop/Disc.asset");
            root=new GameObject("P2_Environment").transform;
            var controller=root.gameObject.AddComponent<P2Atmosphere>();
            var rig=root.gameObject.AddComponent<WeatherRig>();controller.weather=rig;
            particleMaterial=Material("RainSnow",Shader.Find("Sprites/Default"),square.texture);
            fogMaterial=Material("Fog",Shader.Find("Sprites/Default"),FogTexture());
            rig.rain=Weather("Rain",220,90,1.3f,new Vector2(.018f,.24f),new Vector2(-.9f,-4.8f),new Color(.68f,.82f,.92f,.48f),false);
            rig.snow=Weather("Snow",120,15,5,new Vector2(.055f,.055f),new Vector2(.12f,-.9f),new Color(.93f,.95f,.91f,.8f),false);
            var noise=rig.snow.noise;noise.enabled=true;noise.strength=.18f;noise.frequency=.6f;
            rig.fog=Weather("Fog",28,2.4f,8,new Vector2(4.5f,.9f),new Vector2(.28f,0),new Color(.72f,.82f,.8f,.065f),true);
            rig.tint=Visual("Outside Night Tint",root,Vector2.zero,new Vector2(12.35f,4.7f),"WeatherOutside",50,C("FFFFFF"));
            rig.tint.transform.localPosition=new Vector3(0,1.3f,0);rig.tint.color=Color.clear;
            rig.day=Color.clear;rig.night=new Color(.08f,.15f,.31f,.40f);rig.blendSpeed=2;
            controller.sun=GameObject.Find("Afternoon Sun").GetComponent<SpriteRenderer>();
            controller.lantern=GameObject.Find("Lantern Globe").GetComponent<SpriteRenderer>();
            controller.townWindows=UnityEngine.Object.FindObjectsByType<SpriteRenderer>().Where(r=>r.name.StartsWith("Town Window ")).ToArray();
            var glow=Material("UnlitGlow",Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default"),null);
            controller.sun.sharedMaterial=glow;controller.lantern.sharedMaterial=glow;rig.tint.sharedMaterial=glow;
            foreach(var window in controller.townWindows)window.sharedMaterial=glow;
            BuildWalkers(controller);
            var lit=Material("InteriorLit",Shader.Find("Universal Render Pipeline/2D/Sprite-Lit-Default"),null);
            foreach(var r in UnityEngine.Object.FindObjectsByType<SpriteRenderer>())if(new[]{"Window","Counter","Items"}.Contains(r.sortingLayerName)&&r!=controller.lantern)r.sharedMaterial=lit;
            controller.globalLight=Light("Interior Day Night",Light2D.LightType.Global,Vector2.zero,1,Color.white);
            controller.lanternLight=Light("Lantern Light",Light2D.LightType.Point,new Vector2(7.7f,1.98f),1.1f,new Color(1,.67f,.3f));
            controller.lanternLight.pointLightOuterRadius=4.3f;controller.lanternLight.pointLightInnerRadius=.25f;
            controller.rainAudio=Audio("Rain Ambience","amb_rain");controller.windAudio=Audio("Wind Ambience","amb_wind");
            controller.marketAudio=Audio("Market Ambience","amb_market_murmur");controller.nightAudio=Audio("Night Ambience","amb_night");controller.fireAudio=Audio("Fire Ambience","amb_fire");
            var profile=GameObject.Find("P1_EmptyShop").GetComponent<Shop2D.M10_SceneTemplate.SceneProfile>();profile.night=true;profile.weather=1;profile.crowd=6;
            UI(controller);
            AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene,ScenePath);
            Selection.activeGameObject=root.gameObject;Debug.Log("P2 atmosphere scene saved: "+ScenePath);
        }
        static Material Material(string name,Shader shader,Texture texture)
        {
            if(!shader)throw new InvalidOperationException("Missing shader for "+name);
            string path="Assets/Merchant/Art/WeatherMaterials/"+name+".mat";
            var material=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!material){material=new Material(shader);AssetDatabase.CreateAsset(material,path);}
            if(texture)material.mainTexture=texture;return material;
        }
        static Texture2D FogTexture()
        {
            const string path="Assets/Merchant/Art/WeatherMaterials/FogSoft.asset";
            var existing=AssetDatabase.LoadAssetAtPath<Texture2D>(path);if(existing)return existing;
            var texture=new Texture2D(64,64,TextureFormat.RGBA32,false);texture.name="Soft fog falloff";texture.wrapMode=TextureWrapMode.Clamp;
            for(int y=0;y<64;y++)for(int x=0;x<64;x++) {
                float nx=(x+.5f)/32-1,ny=(y+.5f)/32-1,r2=nx*nx+ny*ny;
                float alpha=Mathf.Exp(-2*r2)*Mathf.Pow(Mathf.Clamp01(1-r2),2);
                texture.SetPixel(x,y,new Color(1,1,1,alpha));
            }
            texture.Apply();AssetDatabase.CreateAsset(texture,path);return texture;
        }
        static SpriteRenderer Visual(string name,Transform parent,Vector2 position,Vector2 size,string layer,int order,Color color,bool circle=false)
        {
            var go=new GameObject(name,typeof(SpriteRenderer));go.transform.SetParent(parent,false);go.transform.localPosition=position;
            var r=go.GetComponent<SpriteRenderer>();r.sprite=circle?disc:square;r.drawMode=SpriteDrawMode.Sliced;r.size=size;r.color=color;
            r.sortingLayerName=layer;r.sortingOrder=order;r.maskInteraction=SpriteMaskInteraction.VisibleInsideMask;return r;
        }
        static ParticleSystem Weather(string name,int cap,float rate,float life,Vector2 size,Vector2 velocity,Color color,bool fog)
        {
            var go=new GameObject(name,typeof(ParticleSystem));go.transform.SetParent(root,false);go.transform.localPosition=new Vector3(0,fog?1.0f:3.8f,0);
            var ps=go.GetComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);ps.useAutoRandomSeed=false;ps.randomSeed=(uint)(name=="Rain"?123:name=="Snow"?456:789);
            var main=ps.main;main.loop=true;main.playOnAwake=false;main.simulationSpace=ParticleSystemSimulationSpace.World;main.maxParticles=cap;main.startLifetime=life;main.startSpeed=0;
            main.startSize3D=true;main.startSizeX=size.x;main.startSizeY=size.y;main.startSizeZ=1;main.startColor=color;
            var emission=ps.emission;emission.rateOverTime=rate;
            var shape=ps.shape;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=new Vector3(12.5f,fog?3.8f:.1f,.01f);
            var movement=ps.velocityOverLifetime;movement.enabled=true;movement.space=ParticleSystemSimulationSpace.World;movement.x=velocity.x;movement.y=velocity.y;movement.z=0;
            var renderer=ps.GetComponent<ParticleSystemRenderer>();renderer.renderMode=ParticleSystemRenderMode.Billboard;renderer.alignment=ParticleSystemRenderSpace.World;
            renderer.sharedMaterial=fog?fogMaterial:particleMaterial;renderer.sortingLayerName="WeatherOutside";renderer.sortingOrder=fog?10:20;
            renderer.maskInteraction=SpriteMaskInteraction.VisibleInsideMask;return ps;
        }
        static void BuildWalkers(P2Atmosphere controller)
        {
            var pool=new GameObject("Walker Pool").transform;pool.SetParent(root,false);controller.walkers=new WalkerMotion[20];
            for(int i=0;i<20;i++) {
                var go=new GameObject("Walker "+i.ToString("00"));go.transform.SetParent(pool,false);go.transform.localPosition=new Vector3(-6+i*.63f,-.70f+(i%3)*.04f,0);
                float scale=.78f+(i%3)*.11f;go.transform.localScale=Vector3.one*scale;
                var coat=Visual("Coat",go.transform,new Vector2(0,.32f),new Vector2(.32f,.52f),"Walkers",5,C(new[]{"354C49","514C44","4A5650","41434A"}[i%4]));
                Visual("Head",go.transform,new Vector2(0,.73f),new Vector2(.22f,.24f),"Walkers",6,C("777665"),true);
                Visual("Hat",go.transform,new Vector2(0,.86f),new Vector2(.34f,.08f),"Walkers",7,C("343E3A"));
                Visual("Leg L",go.transform,new Vector2(-.085f,-.025f),new Vector2(.085f,.25f),"Walkers",4,C("34423E"));
                Visual("Leg R",go.transform,new Vector2(.085f,-.025f),new Vector2(.085f,.25f),"Walkers",4,C("34423E"));
                var walker=go.AddComponent<WalkerMotion>();walker.span=7;walker.speed=(.48f+(i%5)*.13f)*(i%2==0?1:-1);walker.bob=.025f;walker.sprite=coat;
                controller.walkers[i]=walker;go.SetActive(i<6);
            }
        }
        static Light2D Light(string name,Light2D.LightType kind,Vector2 pos,float intensity,Color color)
        {
            var go=new GameObject(name,typeof(Light2D));go.transform.SetParent(root,false);go.transform.localPosition=pos;
            var light=go.GetComponent<Light2D>();light.lightType=kind;light.intensity=intensity;light.color=color;
            var serialized=new SerializedObject(light);var layers=serialized.FindProperty("m_ApplyToSortingLayers");
            string[] names=kind==Light2D.LightType.Global?new[]{"Sky","Far","Street","Walkers","WeatherOutside","Window","Customer","Counter","Items","Effects"}:new[]{"Window","Counter","Items"};layers.arraySize=names.Length;
            for(int i=0;i<names.Length;i++)layers.GetArrayElementAtIndex(i).intValue=SortingLayer.NameToID(names[i]);
            serialized.ApplyModifiedPropertiesWithoutUndo();return light;
        }
        static AudioSource Audio(string name,string clip)
        {
            var go=new GameObject(name,typeof(AudioSource));go.transform.SetParent(root,false);var source=go.GetComponent<AudioSource>();
            source.clip=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Merchant/Audio/Ambience/"+clip+".wav");
            if(!source.clip)throw new InvalidOperationException("Missing ambience "+clip);
            source.loop=true;source.playOnAwake=false;source.spatialBlend=0;source.volume=0;return source;
        }
        static void UI(P2Atmosphere controller)
        {
            var canvas=GameObject.Find("Shop Canvas").transform;var footer=canvas.Find("Footer");
            foreach(var name in new[]{"LEDGER Slot","DOCUMENTS Slot","STORAGE Slot"})UnityEngine.Object.DestroyImmediate(footer.Find(name).gameObject);
            controller.headline=footer.Find("Review Note").GetComponent<Text>();controller.detail=footer.Find("Review Detail").GetComponent<Text>();
            controller.phase=canvas.Find("Header/Phase").GetComponent<Text>();controller.phase.text="02   /   ATMOSPHERE";
            canvas.Find("Header/Status").GetComponent<Text>().text="ENVIRONMENT PREVIEW";
            controller.rainButton=Button(footer,"RAIN",970);controller.snowButton=Button(footer,"SNOW",1120);
            controller.fogButton=Button(footer,"FOG",1270);controller.nightButton=Button(footer,"NIGHT",1420);
            controller.walkersButton=Button(footer,"WALKERS",1570);controller.soundButton=Button(footer,"SOUND",1720);
        }
        static Button Button(Transform parent,string label,float x)
        {
            var go=new GameObject("Toggle "+label,typeof(RectTransform),typeof(Image),typeof(UnityEngine.UI.Button));go.transform.SetParent(parent,false);
            var rect=go.GetComponent<RectTransform>();rect.anchorMin=rect.anchorMax=Vector2.zero;rect.anchoredPosition=new Vector2(x,55);rect.sizeDelta=new Vector2(136,56);
            var image=go.GetComponent<Image>();image.sprite=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Merchant/Art/MerchantUI/button_normal.png");image.type=Image.Type.Sliced;
            var button=go.GetComponent<UnityEngine.UI.Button>();button.targetGraphic=image;button.transition=Selectable.Transition.None;
            var textGo=new GameObject("Label",typeof(RectTransform),typeof(Text));textGo.transform.SetParent(go.transform,false);
            var tRect=textGo.GetComponent<RectTransform>();tRect.anchorMin=Vector2.zero;tRect.anchorMax=Vector2.one;tRect.offsetMin=tRect.offsetMax=Vector2.zero;
            var text=textGo.GetComponent<Text>();text.text=label;text.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");text.fontSize=17;text.alignment=TextAnchor.MiddleCenter;text.color=C("E9D8AB");text.raycastTarget=false;return button;
        }
    }
}
