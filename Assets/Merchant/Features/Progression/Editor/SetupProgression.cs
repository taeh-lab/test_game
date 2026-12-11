using System;
using Merchant.Features.ShopFoundation;
using Merchant.Features.ShopFoundation.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Merchant.Features.Progression.Editor
{
    public static class SetupProgression
    {
        const string Prefabs="Assets/Merchant/Prefabs/Progression";
        static Font font;
        [MenuItem("Tools/Merchant/Progression/Set Up Shared Tree")]
        public static void Setup()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling||EditorUtility.scriptCompilationFailed)throw new InvalidOperationException("Clean Edit mode required");
            for(int i=0;i<UnityEngine.SceneManagement.SceneManager.sceneCount;i++)if(UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).isDirty)throw new InvalidOperationException("Save scene changes first");
            ShopCsvImporter.Import();
            var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();if(scene.path!=BuildMerchantShop.ScenePath)scene=EditorSceneManager.OpenScene(BuildMerchantShop.ScenePath);
            var app=UnityEngine.Object.FindFirstObjectByType<ShopApplication>();app.catalog=AssetDatabase.LoadAssetAtPath<ShopCatalog>(ShopCsvImporter.Output);
            if(app.menus.progression){Selection.activeGameObject=app.menus.progression.gameObject;return;}
            font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");ShopCsvImporter.Folder(Prefabs);
            var config=ProgressionAssets.Asset<SkillTreeUIConfig>("ProgressionUI");config.layout=AssetDatabase.LoadAssetAtPath<SkillTreeLayout>(ProgressionAssets.Root+"ProgressionLayout.asset");
            config.cellSize=new Vector2(210,110);config.spacing=new Vector2(40,60);config.connectionThickness=4;
            config.availableColor=new Color(.32f,.47f,.36f);config.lockedColor=new Color(.17f,.23f,.21f);config.maxedColor=new Color(.65f,.48f,.22f);
            var node=Box("Node",null,Vector2.zero,config.cellSize);var button=node.gameObject.AddComponent<Button>();
            var nodeView=node.gameObject.AddComponent<SkillNodeButton>();nodeView.button=button;nodeView.backgroundImage=node.GetComponent<Image>();nodeView.backgroundImage.raycastTarget=true;button.targetGraphic=nodeView.backgroundImage;
            nodeView.iconImage=Box("Icon",node,new Vector2(0,30),new Vector2(25,25)).GetComponent<Image>();nodeView.levelText=Label("Level",node,"",new Vector2(0,-5),new Vector2(200,95),16);
            config.nodeButtonPrefab=Save(nodeView,"Node.prefab");
            var line=Box("Connection",null,Vector2.zero,new Vector2(1,4)).gameObject.AddComponent<SkillTreeConnectionLine>();line.GetComponent<Image>().color=new Color(.63f,.61f,.39f);
            config.connectionLinePrefab=Save(line,"Line.prefab");EditorUtility.SetDirty(config);AssetDatabase.SaveAssetIfDirty(config);
            var panel=Box("Inheritance Tree",app.menus.transform,Vector2.zero,new Vector2(1920,1080),true);
            var view=panel.gameObject.AddComponent<ProgressionPanel>();var runtime=panel.gameObject.AddComponent<SkillTreeRuntime>();runtime.app=app;
            runtime.treeData=AssetDatabase.LoadAssetAtPath<SkillTreeData>(ProgressionAssets.Root+"ProgressionTree.asset");view.runtime=runtime;
            view.header=Label("Header",panel,"INHERITANCE",new Vector2(0,420),new Vector2(1850,175),25);
            var viewport=Box("Viewport",panel,new Vector2(-280,-25),new Vector2(1240,680),true);viewport.gameObject.AddComponent<RectMask2D>();
            var content=Rect("Content",viewport,Vector2.zero,new Vector2(1450,850));
            var lines=Rect("Lines",content,Vector2.zero,content.sizeDelta);var nodes=Rect("Nodes",content,Vector2.zero,content.sizeDelta);
            var scroll=viewport.gameObject.AddComponent<SkillTreeScrollRect>();scroll.viewport=viewport;scroll.content=content;scroll.horizontal=scroll.vertical=true;
            var tooltipPanel=Box("Hover Detail",panel,new Vector2(680,15),new Vector2(500,540),true);var tooltip=tooltipPanel.gameObject.AddComponent<SkillTooltip>();tooltip.panel=tooltipPanel.gameObject;
            tooltip.text=Label("Tooltip",tooltipPanel,"",Vector2.zero,new Vector2(470,510),20);tooltipPanel.gameObject.SetActive(false);
            view.details=Label("Selected Detail",panel,"Select a node",new Vector2(680,15),new Vector2(490,530),21);
            view.buy=Button("BUY LEVEL",panel,new Vector2(550,-330),new Vector2(230,55));view.equip=Button("EQUIP",panel,new Vector2(810,-330),new Vector2(230,55));
            view.confirm=Button("START RUN",panel,new Vector2(250,-465),new Vector2(460,65));view.confirmLabel=view.confirm.GetComponentInChildren<Text>();
            view.cancel=Button("BACK",panel,new Vector2(-250,-465),new Vector2(460,65));
            var builder=panel.gameObject.AddComponent<SkillTreeUIBuilder>();builder.runtime=runtime;builder.config=config;builder.nodesRoot=nodes;builder.linesRoot=lines;builder.tooltip=tooltip;view.builder=builder;
            // Fixed details render below hover overlay, controls remain outside it.
            tooltipPanel.SetAsLastSibling();builder.Build();app.menus.progression=view;
            app.menus.relicsOpen.GetComponentInChildren<Text>().text="INHERITANCE TREE";
            panel.gameObject.SetActive(false);EditorUtility.SetDirty(app.menus);EditorSceneManager.MarkSceneDirty(scene);
            if(!EditorSceneManager.SaveScene(scene))throw new InvalidOperationException("Scene save failed");Selection.activeGameObject=panel.gameObject;
        }
        static T Save<T>(T view,string name) where T:Component
        {
            string path=Prefabs+"/"+name;if(System.IO.File.Exists(path)){var existing=AssetDatabase.LoadAssetAtPath<GameObject>(path)?.GetComponent<T>();if(!existing)throw new InvalidOperationException("Prefab type conflict: "+path);UnityEngine.Object.DestroyImmediate(view.gameObject);return existing;}
            var result=PrefabUtility.SaveAsPrefabAsset(view.gameObject,path).GetComponent<T>();UnityEngine.Object.DestroyImmediate(view.gameObject);return result;
        }
        static RectTransform Rect(string name,Transform parent,Vector2 pos,Vector2 size)
        {
            var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(parent,false);r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);r.anchoredPosition=pos;r.sizeDelta=size;return r;
        }
        static RectTransform Box(string name,Transform parent,Vector2 pos,Vector2 size,bool blocks=false)
        {
            var r=Rect(name,parent,pos,size);var img=r.gameObject.AddComponent<Image>();img.color=new Color(.10f,.17f,.14f,.99f);img.raycastTarget=blocks;return r;
        }
        static Text Label(string name,Transform parent,string text,Vector2 pos,Vector2 size,int fontSize)
        {
            var r=Rect(name,parent,pos,size);var t=r.gameObject.AddComponent<Text>();t.font=font;t.text=text;t.fontSize=fontSize;t.alignment=TextAnchor.MiddleCenter;t.color=new Color(.94f,.88f,.73f);t.raycastTarget=false;return t;
        }
        static Button Button(string text,Transform parent,Vector2 pos,Vector2 size)
        {
            var r=Box(text,parent,pos,size,true);var b=r.gameObject.AddComponent<Button>();b.targetGraphic=r.GetComponent<Image>();b.targetGraphic.color=new Color(.3f,.43f,.34f);Label("Label",r,text,Vector2.zero,size,20);return b;
        }
    }
}
