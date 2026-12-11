using System.Linq;
using Merchant.Features.ShopFoundation.Domain;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Merchant.Features.ShopFoundation
{
    public sealed class MagnifierObject:TableTool
    {
        public Text label;public string toolId="lens";
        public StatEvaluation LastEvaluation { get; private set; }
        Vector2 home,offset;bool held;
        void Start(){home=Rect.anchoredPosition;}
        ToolRow Tool=>app.Session.Run.database.tools.First(t=>t.id==toolId&&t.action=="appraise");
        public override void RefreshData(){if(label)label.text=Tool.name+"\n"+app.Session.Appraisal.Preview(Tool.id).Value.ToString("0.00",System.Globalization.CultureInfo.InvariantCulture)+"x";}
        public override void Down(Vector2 p){home=Rect.anchoredPosition;offset=home-Point(p);held=true;transform.SetAsLastSibling();}
        public override void Move(Vector2 p)
        {
            if(!held)return;Rect.anchoredPosition=Point(p)+offset;var item=app.table.Hit(p);if(item)Preview(item.ItemId);else app.zoom.Hide();
        }
        public override void Up(Vector2 p){var item=app.table.Hit(p);held=false;Rect.anchoredPosition=home;if(item)Apply(item.ItemId);else app.zoom.Hide();}
        public override void Preview(string id){LastEvaluation=app.Session.Appraisal.Preview(Tool.id,id);app.zoom.Show(id,LastEvaluation.Value,false);}
        public override void Apply(string id)
        {
            var result=app.Execute(()=>app.Session.Appraisal.Apply(Tool.id,id));
            if(result.ok)LastEvaluation=app.Session.Appraisal.LastEvaluation;
            else if(result.code=="already_appraised")LastEvaluation=app.Session.Appraisal.Preview(Tool.id,id);
            else return;
            app.zoom.Show(id,LastEvaluation.Value,true);app.Refresh();
        }
        public override void Cancel(){held=false;Rect.anchoredPosition=home;}
    }

}
