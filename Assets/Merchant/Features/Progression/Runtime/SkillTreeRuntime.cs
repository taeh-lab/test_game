using System;
using System.Linq;
using Merchant.Features.ShopFoundation;
using Merchant.Features.ShopFoundation.Domain;
using UnityEngine;

namespace Merchant.Features.Progression
{
    // Merchant adapter replacing upstream wallet, PlayerPrefs, and effect aggregation.
    public sealed class SkillTreeRuntime : MonoBehaviour
    {
        public ShopApplication app;public SkillTreeData treeData;
        public SkillTreeData TreeData => treeData;
        public event Action OnTreeChanged;
        public event Action<SkillNodeData> OnSelected;
        public SkillNodeData Selected { get; private set; }
        public void ClearSelection(){Selected=null;}
        void OnEnable(){if(app)app.ProfileChanged+=Refresh;}
        void OnDisable(){if(app)app.ProfileChanged-=Refresh;}
        public void Refresh()=>OnTreeChanged?.Invoke();
        public ProgressionNodeRow Row(string id)=>app?ProgressionRules.Nodes(app.catalog.database).FirstOrDefault(n=>n.id==id):null;
        public int GetLevel(string id)=>app?.Document==null||Row(id)==null?0:ProgressionRules.Level(app.Document.profile,Row(id),app.catalog.database);
        public bool CanBuy(SkillNodeData node)=>app&&app.Document!=null&&node!=null&&new ProgressionService(app.Document.profile,app.catalog.database).CanBuy(node.id).ok;
        public bool IsEquipped(SkillNodeData node)=>node!=null&&app?.Document!=null&&Row(node.id)!=null&&app.Document.profile.equippedRelics.Contains(Row(node.id).relic);
        public bool ShouldShowNode(SkillNodeData node)=>node!=null; // Keep the whole small tree discoverable.
        public SkillNodeVisualState GetVisualState(SkillNodeData node)=>GetLevel(node.id)>=node.maxLevel?SkillNodeVisualState.Maxed:CanBuy(node)?SkillNodeVisualState.Available:SkillNodeVisualState.Locked;
        public bool SelectNode(SkillNodeData node){if(node==null||treeData.GetNodeById(node.id)!=node)return false;Selected=node;OnSelected?.Invoke(node);return true;}
        public void BuySelected(){if(Selected!=null)app.CommitProgression(s=>s.Buy(Selected.id),"progression.purchased",Selected.id);}
        public void ToggleSelected(){if(Selected!=null)app.CommitProgression(s=>s.Toggle(Selected.id),IsEquipped(Selected)?"progression.unequipped":"progression.equipped",Selected.id);}
        public string Describe(SkillNodeData node)
        {
            if(node==null||app?.Document==null)return "Select a node";
            var row=Row(node.id);int level=GetLevel(node.id);
            string requirements=row.prerequisites.Length==0?"None":string.Join(", ",row.prerequisites);
            string state=new ProgressionService(app.Document.profile,app.catalog.database).CanBuy(node.id).code;
            return row.name+"\nLevel "+level+" / "+row.maxLevel+"\n"+row.description+"\n\nNext cost: "+(level>=row.maxLevel?"MAX":ProgressionRules.Cost(row,level)+" P")+
                "\nRequires: "+requirements+"\nEquip capacity: "+row.capacity+"\n"+(IsEquipped(node)?"EQUIPPED":"")+"\n"+state;
        }
    }
}
