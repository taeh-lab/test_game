using System;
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

namespace Merchant.AudioSynthesisLab.Editor
{
    public static class AudioLabSceneBuilder
    {
        public const string ScenePath=AudioRecipeBaker.Generated+"/Scenes/AudioSynthesisLab.unity";
        static Font font;
        static Color C(string hex) { ColorUtility.TryParseHtmlString("#"+hex,out var c);return c; }
        static RectTransform Rect(string name,Transform parent,Vector2 position,Vector2 size)
        {
            var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(parent,false);r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);r.anchoredPosition=position;r.sizeDelta=size;return r;
        }
        static Image Box(string name,Transform parent,Vector2 p,Vector2 size,string color,bool hit=false) { var r=Rect(name,parent,p,size);var image=r.gameObject.AddComponent<Image>();image.color=C(color);image.raycastTarget=hit;return image; }
        static Text Label(string name,Transform parent,string value,Vector2 p,Vector2 size,int textSize=20,string color="E5D3AB") { var r=Rect(name,parent,p,size);var text=r.gameObject.AddComponent<Text>();text.font=font;text.fontSize=textSize;text.color=C(color);text.text=value;text.raycastTarget=false;text.alignment=TextAnchor.MiddleLeft;return text; }
        static Button Button(string name,Transform parent,Vector2 p,Vector2 size,UnityAction call)
        {
            var image=Box(name,parent,p,size,"365355",true);var b=image.gameObject.AddComponent<Button>();b.targetGraphic=image;var colors=b.colors;colors.highlightedColor=C("AAC7B9");colors.pressedColor=C("D8AD68");b.colors=colors;
            var caption=Label("Caption",image.transform,name,Vector2.zero,size-Vector2.one*12,18);caption.alignment=TextAnchor.MiddleCenter;if(call!=null)UnityEventTools.AddPersistentListener(b.onClick,call);return b;
        }
        [MenuItem("Tools/Merchant/Audio Synthesis Lab/2 - Build New Preview Scene")]
        public static void Build()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stop Play Mode first.");
            if(File.Exists(ScenePath))return;
            var cues=new AudioCue[4];for(int i=0;i<cues.Length;i++) { cues[i]=AssetDatabase.LoadAssetAtPath<AudioCue>(AudioRecipeBaker.Generated+"/Cues/"+AudioRecipeBaker.CueIds[i]+".asset");if(!cues[i])throw new FileNotFoundException("Bake audio first: "+AudioRecipeBaker.CueIds[i]); }
            Directory.CreateDirectory(AudioRecipeBaker.Generated+"/Scenes");Directory.CreateDirectory(AudioRecipeBaker.Generated+"/Prefabs");AssetDatabase.Refresh();font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var previous=SceneManager.GetActiveScene();var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);SceneManager.SetActiveScene(scene);
            try {
                var root=new GameObject("Merchant Audio Synthesis Lab");var lab=root.AddComponent<AudioLab>();lab.cues=cues;lab.primitives=new AudioClip[SourceBank.Ids.Length];for(int i=0;i<lab.primitives.Length;i++)lab.primitives[i]=AssetDatabase.LoadAssetAtPath<AudioClip>(AudioRecipeBaker.Generated+"/Primitives/"+SourceBank.Ids[i]+".wav");
                lab.voices=new AudioSource[12];for(int i=0;i<lab.voices.Length;i++) {var go=new GameObject("Voice "+(i+1),typeof(AudioSource));go.transform.SetParent(root.transform);var source=go.GetComponent<AudioSource>();source.playOnAwake=false;source.loop=false;source.spatialBlend=0;source.volume=.22f;lab.voices[i]=source;}
                root.AddComponent<AudioLabSmokeProbe>().lab=lab;
                var camera=new GameObject("Preview Camera",typeof(Camera),typeof(AudioListener));camera.transform.SetParent(root.transform);camera.transform.localPosition=new Vector3(0,0,-10);camera.GetComponent<Camera>().backgroundColor=C("17282E");camera.GetComponent<Camera>().clearFlags=CameraClearFlags.SolidColor;
                var ui=new GameObject("Audio Lab Canvas",typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));ui.transform.SetParent(root.transform);ui.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;var scaler=ui.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1600,900);scaler.matchWidthOrHeight=.5f;var screen=ui.transform;
                var input=new GameObject("Preview Input",typeof(EventSystem),typeof(InputSystemUIInputModule));input.transform.SetParent(root.transform);input.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
                Box("Background",screen,Vector2.zero,new Vector2(1600,900),"17282E");Label("Heading",screen,"MERCHANT / AUDIO SYNTHESIS ATELIER",new Vector2(0,385),new Vector2(1420,60),32);
                Label("Subtitle",screen,"SOURCE BANK  >  MATERIAL LAYERS  >  SOUND RECIPES",new Vector2(0,335),new Vector2(1420,36),19,"9DB5B4");
                Box("Cue panel",screen,new Vector2(-510,-15),new Vector2(360,620),"233B40");Label("Cue heading",screen,"01 / COMPOSITES",new Vector2(-510,245),new Vector2(300,38),22);
                Button("COIN DROP",screen,new Vector2(-510,175),new Vector2(300,58),lab.SelectCoin);Button("WOOD FRICTION",screen,new Vector2(-510,100),new Vector2(300,58),lab.SelectWood);Button("DRAWER OPEN",screen,new Vector2(-510,25),new Vector2(300,58),lab.SelectDrawer);Button("COIN POUCH",screen,new Vector2(-510,-50),new Vector2(300,58),lab.SelectPouch);
                lab.variantLabel=Label("Variant",screen,"",new Vector2(-510,-125),new Vector2(300,34),20);Button("NEXT VARIATION",screen,new Vector2(-510,-190),new Vector2(300,48),lab.NextVariant);
                lab.title=Label("Cue name",screen,"COIN DROP",new Vector2(190,245),new Vector2(850,52),32);lab.status=Label("Status",screen,"READY",new Vector2(190,195),new Vector2(850,40),20,"9DB5B4");
                Button("PLAY BAKED",screen,new Vector2(-80,125),new Vector2(250,56),lab.PlayBaked);Button("PLAY LAYERS",screen,new Vector2(195,125),new Vector2(250,56),lab.PlayLayers);Button("STOP",screen,new Vector2(470,125),new Vector2(250,56),lab.Stop);
                lab.modeLabel=Label("Mode",screen,"MODE / BAKED",new Vector2(180,70),new Vector2(780,32),17,"9DB5B4");lab.layerLabels=new Text[12];
                for(int i=0;i<12;i++) {
                    float x=i%2==0?-5:405,y=15-(i/2)*42;var button=Button("LAYER "+i,screen,new Vector2(x,y),new Vector2(390,34),null);var control=button.gameObject.AddComponent<LayerButton>();control.lab=lab;control.index=i;UnityEventTools.AddPersistentListener(button.onClick,control.Toggle);lab.layerLabels[i]=button.GetComponentInChildren<Text>();lab.layerLabels[i].fontSize=15;lab.layerLabels[i].alignment=TextAnchor.MiddleLeft;
                }
                Box("Meter background",screen,new Vector2(150,-260),new Vector2(620,12),"263E41");lab.levelBar=Box("Output meter",screen,new Vector2(-160,-260),new Vector2(0,12),"98BC9A").rectTransform;lab.levelBar.pivot=new Vector2(0,.5f);
                Box("Progress background",screen,new Vector2(150,-287),new Vector2(620,5),"263E41");lab.progressBar=Box("Progress",screen,new Vector2(-160,-287),new Vector2(0,5),"D8AD68").rectTransform;lab.progressBar.pivot=new Vector2(0,.5f);
                Label("Volume label",screen,"VOLUME",new Vector2(-60,-330),new Vector2(160,30),17);var slider=Rect("Volume",screen,new Vector2(160,-330),new Vector2(300,24)).gameObject.AddComponent<Slider>();
                Box("Track",slider.transform,Vector2.zero,new Vector2(300,8),"365355");var handle=Box("Handle",slider.transform,Vector2.zero,new Vector2(18,26),"D8AD68",true);slider.handleRect=handle.rectTransform;slider.targetGraphic=handle;slider.minValue=0;slider.maxValue=.6f;slider.SetValueWithoutNotify(.22f);UnityEventTools.AddPersistentListener(slider.onValueChanged,lab.SetVolume);lab.volumeSlider=slider;
                Button("MUTE",screen,new Vector2(500,-330),new Vector2(160,42),lab.ToggleMute);
                Label("Source heading",screen,"02 / SOURCE BANK",new Vector2(-510,-295),new Vector2(300,35),20);lab.primitiveLabel=Label("Source name",screen,"sine_440",new Vector2(-510,-334),new Vector2(300,30),18,"9DB5B4");Button("NEXT SOURCE",screen,new Vector2(-585,-385),new Vector2(145,42),lab.NextPrimitive);Button("PLAY SOURCE",screen,new Vector2(-420,-385),new Vector2(145,42),lab.PlayPrimitive);
                Label("Footer",screen,"Original synthesized test sounds / No game logic connected",new Vector2(200,-405),new Vector2(820,30),17,"9DB5B4");
                PrefabUtility.SaveAsPrefabAsset(root,AudioRecipeBaker.Generated+"/Prefabs/AudioSynthesisLab.prefab");if(!EditorSceneManager.SaveScene(scene,ScenePath))throw new IOException("Cannot save audio lab scene.");
            }
            finally{if(previous.IsValid()&&previous.isLoaded)SceneManager.SetActiveScene(previous);EditorSceneManager.CloseScene(scene,true);}
        }
        [MenuItem("Tools/Merchant/Audio Synthesis Lab/3 - Open Preview Scene")]
        public static void Open()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stop Play Mode first.");for(int i=0;i<SceneManager.sceneCount;i++)if(SceneManager.GetSceneAt(i).isDirty)throw new InvalidOperationException("Save your scene changes first.");EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Single);
        }
    }
}
