using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class StarterAudit
{
    public static void VerifyCandidate()
    {
        Check();
        string path="Assets/Samples/Resources/Starter/";
        var n=StarterKit.Sample.StarterChecks.Run(System.IO.File.ReadAllText(path+"items.csv"),System.IO.File.ReadAllText(path+"labels.csv"));
        Debug.Log("STARTER_LOGIC_OK "+n);
    }

    [MenuItem("Tools/Starter Kit/Check demo references")]
    public static void Check()
    {
        int count=0;
        var folder="Assets/Samples/Resources/Starter/";
        var items=AssetDatabase.LoadAssetAtPath<TextAsset>(folder+"items.csv");
        var labels=AssetDatabase.LoadAssetAtPath<TextAsset>(folder+"labels.csv");
        if(!items || !labels) throw new Exception("Missing CSV");
        var catalog=new StarterKit.Data.Catalog(items.text,labels.text);
        if(catalog.Entries.Count==0) throw new Exception("Missing items");
        foreach(var entry in EditorBuildSettings.scenes.Where(x=>x.enabled && x.path.StartsWith("Assets/Samples/",StringComparison.Ordinal)))
        {
            var scene=EditorSceneManager.OpenPreviewScene(entry.path);
            try
            {
                var objects=scene.GetRootGameObjects().SelectMany(x=>x.GetComponentsInChildren<Transform>(true)).ToArray();
                if(objects.Any(x=>GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(x.gameObject)>0))
                    throw new Exception("Missing script in "+entry.path);
                if(objects.Count(x=>x.GetComponent("StarterDemo")!=null)!=1) throw new Exception("Missing boot component in "+entry.path);
                count++;
            }
            finally {EditorSceneManager.ClosePreviewScene(scene);}
        }
        if(count!=3)throw new Exception("Expected three enabled sample scenes");
        var asset=AssetDatabase.LoadAssetAtPath<ScriptableObject>("Assets/Modules/Purchasing/Demo/Resources/Starter/PurchaseExample.asset");
        if(System.IO.Directory.Exists("Assets/Modules/Purchasing")&&!asset)throw new Exception("Missing purchase example");
        Debug.Log("STARTER_SCENE_CHECK_OK "+count);
    }
}
