using System;
using System.Linq;
using Merchant.Features.ShopFoundation;
using Merchant.Features.ShopFoundation.Domain;
using UnityEngine;
using UnityEngine.UI;

namespace Merchant.Features.Progression
{
    public sealed class ProgressionPanel:ProgressionPanelBase
    {
        public SkillTreeRuntime runtime;public SkillTreeUIBuilder builder;
        public Button buy,equip,confirm,cancel;public Text header,details,confirmLabel;
        Action confirmed,cancelled;bool bound;
        public override void Open(ShopApplication app,Action onConfirm,Action onCancel,bool startingRun)
        {
            runtime.app=app;confirmed=onConfirm;cancelled=onCancel;
            if(!bound)
            {
                runtime.OnSelected+=_=>Refresh();runtime.OnTreeChanged+=Refresh;
                buy.onClick.AddListener(runtime.BuySelected);equip.onClick.AddListener(runtime.ToggleSelected);
                confirm.onClick.AddListener(()=>confirmed?.Invoke());cancel.onClick.AddListener(()=>cancelled?.Invoke());bound=true;
            }
            confirmLabel.text=startingRun?"START RUN":"DONE";
            gameObject.SetActive(true);runtime.ClearSelection();builder.Build();runtime.Refresh();Refresh();
        }
        public override void Close(){gameObject.SetActive(false);}
        void OnDestroy(){if(runtime&&bound)runtime.OnTreeChanged-=Refresh;}
        public override void Refresh()
        {
            var app=runtime.app;var profile=app?.Document?.profile;
            if(profile==null){header.text="Profile unavailable";buy.interactable=equip.interactable=confirm.interactable=false;return;}
            var data=app.catalog.database;int used=ProgressionRules.UsedCapacity(profile,data);
            var sources=profile.equippedRelics.Select(id=>"relic."+id).Concat(new[]{"difficulty."+app.menus.SelectedDifficultyId});var numbers=new NumberRules(data,sources,ProgressionRules.Capture(profile,data));
            header.text="INHERITANCE "+profile.points+" P  /  CAPACITY "+used+" / "+data.rules.equipLimit+
                "\nNext run ("+app.menus.SelectedDifficultyId+"): start "+numbers.Value("starting_gold",data.rules.startingGold)+" G / living "+numbers.Value("living_cost",data.rules.livingCost)+" G\n"+app.Status;
            var selected=runtime.Selected;details.text=runtime.Describe(selected);
            buy.interactable=selected!=null&&runtime.CanBuy(selected);
            var row=selected==null?null:runtime.Row(selected.id);
            equip.interactable=row!=null&&!string.IsNullOrEmpty(row.relic)&&runtime.GetLevel(row.id)>0&&
                (runtime.IsEquipped(selected)||used+row.capacity<=data.rules.equipLimit);
            equip.GetComponentInChildren<Text>().text=selected!=null&&runtime.IsEquipped(selected)?"UNEQUIP":"EQUIP";
            confirm.interactable=used<=data.rules.equipLimit;
        }
    }
}
