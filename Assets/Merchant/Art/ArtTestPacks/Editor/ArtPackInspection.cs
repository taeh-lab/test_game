using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Merchant.ArtTestPacks.Editor
{
    public static class ArtPackInspection
    {
        [Serializable] public class SceneResult { public string scene; public int objects, missingScripts, missingReferences, brokenButtons; public List<string> issues = new List<string>(); }
        [Serializable] public class Report { public string unityVersion; public bool compilationFailed; public bool playModeExecuted; public List<SceneResult> scenes = new List<SceneResult>(); }
        public static string Inspect()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Inspection requires Edit Mode.");
            var report=new Report{unityVersion=Application.unityVersion,compilationFailed=EditorUtility.scriptCompilationFailed,playModeExecuted=false};var previous=SceneManager.GetActiveScene();
            foreach(string guid in AssetDatabase.FindAssets("t:Scene",new[]{ArtPackBuilder.Generated+"/Scenes"})) {
                string path=AssetDatabase.GUIDToAssetPath(guid);Scene scene=SceneManager.GetSceneByPath(path);bool opened=!scene.IsValid()||!scene.isLoaded;
                if(opened)scene=EditorSceneManager.OpenScene(path,OpenSceneMode.Additive);
                try {
                    var result=new SceneResult{scene=path};
                    foreach(var root in scene.GetRootGameObjects())foreach(var t in root.GetComponentsInChildren<Transform>(true)) {
                        result.objects++;result.missingScripts+=GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);
                        foreach(var component in t.GetComponents<Component>()) {
                            if(!component)continue;var so=new SerializedObject(component);var p=so.GetIterator();
                            while(p.NextVisible(true))if(p.propertyType==SerializedPropertyType.ObjectReference && p.objectReferenceValue==null && p.objectReferenceEntityIdValue!=EntityId.None){result.missingReferences++;result.issues.Add(t.name+"/"+p.propertyPath);}
                            if(component is Button b)for(int i=0;i<b.onClick.GetPersistentEventCount();i++)if(!b.onClick.GetPersistentTarget(i)||string.IsNullOrEmpty(b.onClick.GetPersistentMethodName(i))){result.brokenButtons++;result.issues.Add(t.name+"/button");}
                            if(component is ObjectWorkbench bench) {
                                if(!bench.dragLayer||!bench.inspection||!bench.document||!bench.drawer||!bench.signals)result.issues.Add("Workbench required reference missing");
                                foreach(var z in bench.zones)if(!z||!z.content||!z.border)result.issues.Add("Drop zone configuration missing");
                            }
                            if(component is WeatherView w && (!w.bounds||!w.profile||!w.particleTemplate||!w.splashTemplate||!w.streakTemplate))result.issues.Add("Weather required reference missing");
                            if(component is DraggableView d && (!d.artwork||!d.shadow||!d.workbench||!d.front||!d.feedback))result.issues.Add("Object required reference missing");
                        }
                    }
                    report.scenes.Add(result);
                }
                finally { if(opened)EditorSceneManager.CloseScene(scene,true); }
            }
            if(previous.IsValid()&&previous.isLoaded)SceneManager.SetActiveScene(previous);
            return JsonUtility.ToJson(report,true);
        }
    }
}
