using System.Linq;
using Merchant.Features.ShopFoundation.Domain;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Merchant.Features.ShopFoundation
{
    public sealed class ItemObject:TableActor
    {
        public Image icon;public Text label;public string ItemId { get; private set; }
        Vector2 down,offset;bool dragging;
        public void Bind(ShopApplication app,string id){this.app=app;ItemId=id;}
        public override void Down(Vector2 p){down=p;offset=Rect.anchoredPosition-Point(p);dragging=false;app.Selected=ItemId;app.Refresh();}
        public override void Move(Vector2 p)
        {
            if(!dragging&&Vector2.Distance(p,down)>10){if(!app.Session.Inventory.BeginDrag(ItemId).ok)return;dragging=true;Rect.localScale=Vector3.one;transform.SetAsLastSibling();}
            if(!dragging)return;Rect.anchoredPosition=Point(p)+offset;
            var lens=app.input.tools.OfType<TableTool>().FirstOrDefault(t=>t.Contains(p));if(lens)lens.Preview(ItemId);else app.zoom.Hide();
        }
        public override void Up(Vector2 p)
        {
            if(!dragging)return;dragging=false;
            var tool=app.input.tools.OfType<TableTool>().FirstOrDefault(t=>t.Contains(p));
            if(tool){app.Session.Inventory.Cancel();tool.Apply(ItemId);return;}
            for(int i=0;i<app.table.slots.Length;i++)if(RectTransformUtility.RectangleContainsScreenPoint(app.table.slots[i],p,null)){int slot=i;app.Execute(()=>app.Session.Inventory.DropSlot(slot));return;}
            if(RectTransformUtility.RectangleContainsScreenPoint(app.table.counter,p,null)){
                var v=app.table.counter.InverseTransformPoint(Rect.position);var rect=app.table.counter.rect;
                app.Execute(()=>app.Session.Inventory.DropCounter((v.x-rect.xMin-50)/(rect.width-100),(v.y-rect.yMin-40)/(rect.height-80)));
            }else app.Session.Inventory.Cancel();app.zoom.Hide();
        }
        public override void Cancel(){dragging=false;app?.Session?.Inventory.Cancel();}
    }

}
