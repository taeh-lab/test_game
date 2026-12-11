using System.Collections.Generic;
using System.IO;
using System.Linq;
using Merchant.Features.ShopFoundation.Domain;
using Merchant.Features.ShopFoundation.Editor;
using UnityEditor;
using UnityEngine;

namespace Merchant.Features.Progression.Editor
{
    public static class ProgressionAssets
    {
        public const string Root="Assets/Merchant/Data/Shop/Generated/";
        public static T Asset<T>(string name) where T:ScriptableObject
        {
            string path=Root+name+".asset";var asset=AssetDatabase.LoadAssetAtPath<T>(path);
            if(!asset){if(File.Exists(path))throw new IOException("Asset type conflict: "+path);asset=ScriptableObject.CreateInstance<T>();AssetDatabase.CreateAsset(asset,path);}
            return asset;
        }
        public static SkillTreeData Sync(ShopDatabase data,IReadOnlyDictionary<string,Sprite> visuals=null)
        {
            ShopCsvImporter.Folder(Root.TrimEnd('/'));
            var currency=Asset<CurrencyDefinition>("InheritanceCurrency");currency.id="inheritance";currency.displayName="Inheritance";
            var tree=Asset<SkillTreeData>("ProgressionTree");tree.treeId="merchant.inheritance.v1";
            tree.nodes=ProgressionRules.Nodes(data).Select(n=>new SkillNodeData{
                id=n.id,title=n.name,description=n.description,maxLevel=n.maxLevel,gridPosition=new Vector2Int(n.x,n.y),
                icon=visuals!=null&&!string.IsNullOrEmpty(n.relic)&&visuals.TryGetValue(n.relic,out var sprite)?sprite:null,
                previousNodeIds=n.prerequisites.ToList(),costs=new List<SkillCost>{new SkillCost{currency=currency,baseAmount=n.cost,formula=CostFormulaType.Linear}}
            }).ToList();
            var layout=Asset<SkillTreeLayout>("ProgressionLayout");
            foreach(var n in tree.nodes)if(!layout.positions.Any(p=>p.id==n.id))layout.positions.Add(new NodePosition{id=n.id,position=n.gridPosition});
            foreach(var obj in new ScriptableObject[]{currency,tree,layout}){EditorUtility.SetDirty(obj);AssetDatabase.SaveAssetIfDirty(obj);}
            return tree;
        }
    }
    [CustomEditor(typeof(SkillTreeData))]
    public sealed class ProgressionCatalogInspector:UnityEditor.Editor
    {
        public override void OnInspectorGUI(){EditorGUILayout.HelpBox("Generated from progression.csv. Rule values are read-only. Visual positions: ProgressionLayout.asset.",MessageType.Info);EditorGUILayout.LabelField("Nodes",((SkillTreeData)target).nodes.Count.ToString());}
    }
    [CustomEditor(typeof(SkillTreeLayout))]
    public sealed class ProgressionLayoutInspector:UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            var layout=(SkillTreeLayout)target;EditorGUILayout.HelpBox("Positions only. Reopen the progression screen after editing. Rule IDs come from CSV.",MessageType.Info);
            foreach(var p in layout.positions){EditorGUI.BeginChangeCheck();var value=EditorGUILayout.Vector2IntField(p.id,p.position);if(EditorGUI.EndChangeCheck()){Undo.RecordObject(layout,"Move skill node");p.position=value;EditorUtility.SetDirty(layout);}}
        }
    }
}
