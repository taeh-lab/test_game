using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
namespace MerchantFramework {
public static class MerchantSetup {
 const string Base="Assets/Merchant/Art/MerchantUI/";
 static Sprite S(string n)=>AssetDatabase.LoadAssetAtPath<Sprite>(Base+n+".png");
 [MenuItem("Tools/Merchant Framework/Create Sandbox")]
 public static void Setup(){if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;foreach(var guid in AssetDatabase.FindAssets("t:Texture2D",new[]{Base.TrimEnd('/')})){var path=AssetDatabase.GUIDToAssetPath(guid);var t=AssetImporter.GetAtPath(path) as TextureImporter;if(t==null)continue;t.textureType=TextureImporterType.Sprite;t.spriteImportMode=SpriteImportMode.Single;t.mipmapEnabled=false;t.alphaIsTransparency=true;int b=path.Contains("button_")?24:path.EndsWith("window.png")?48:0;t.spriteBorder=new Vector4(b,b,b,b);t.SaveAndReimport();}
 var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);var canvas=new GameObject("Merchant Canvas",typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));canvas.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;var sc=canvas.GetComponent<CanvasScaler>();sc.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;sc.referenceResolution=new Vector2(1920,1080);sc.matchWidthOrHeight=.5f;var ui=canvas.AddComponent<MerchantSandbox>();ui.window=S("window");ui.button=S("button_normal");ui.hover=S("button_hover");ui.pressed=S("button_pressed");ui.disabled=S("button_disabled");ui.slot=S("slot_normal");ui.selected=S("card_selected");ui.card=S("card_normal");ui.paper=S("paper");ui.book=S("book_open");
 #if UNITY_2022_2_OR_NEWER
 ui.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
 #else
 ui.font=Resources.GetBuiltinResource<Font>("Arial.ttf");
 #endif
 #if ENABLE_INPUT_SYSTEM
 var es=new GameObject("EventSystem",typeof(EventSystem),typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));
 #else
 var es=new GameObject("EventSystem",typeof(EventSystem),typeof(StandaloneInputModule));
 #endif
 var camera=new GameObject("Camera",typeof(Camera));camera.GetComponent<Camera>().clearFlags=CameraClearFlags.SolidColor;camera.GetComponent<Camera>().backgroundColor=new Color(.08f,.06f,.04f);string scenePath="Assets/Merchant/Sandbox/MerchantSandbox.unity";if(System.IO.File.Exists(scenePath))scenePath=AssetDatabase.GenerateUniqueAssetPath(scenePath);EditorSceneManager.SaveScene(scene,scenePath);Debug.Log("Merchant sandbox created: "+scenePath);}
 [MenuItem("Tools/Merchant Framework/Run Rule Checks")]
 public static void Check(){var s=new MerchantState();Debug.Assert(MerchantRules.Reward(12,8400,5,3,0)==33);Debug.Assert(MerchantRules.Claim(s,"test",12,8400,5,3));Debug.Assert(!MerchantRules.Claim(s,"test",12,8400,5,3));Debug.Assert(MerchantRules.Buy(s,0));Debug.Assert(MerchantRules.Toggle(s,0));MerchantRules.NewRun(s);Debug.Assert(s.gold==1200);Debug.Log("Rule checks executed; inspect Console for assertions.");}
}
}
