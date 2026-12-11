using System.Collections.Generic;
using System.Linq;
using Merchant.Features.ShopFoundation.Domain;
using UnityEngine;
using UnityEngine.UI;

namespace Merchant.Features.ShopFoundation
{
    public sealed class TableSurface:MonoBehaviour
    {
        public ShopApplication app;public Canvas canvas;public RectTransform counter,offer;public RectTransform[] slots;public ItemObject itemPrefab;
        readonly Dictionary<string,ItemObject> objects=new Dictionary<string,ItemObject>();
        public IEnumerable<TableActor> Actors=>objects.Values;
        public ItemObject Hit(Vector2 p)=>objects.Values.Where(v=>v&&v.Contains(p)).OrderByDescending(v=>v.Rect.GetSiblingIndex()).FirstOrDefault();
        public void Clear(){foreach(var v in objects.Values){v.gameObject.SetActive(false);Destroy(v.gameObject);}objects.Clear();}
        public void Sync()
        {
            if(!app||app.Session==null){Clear();return;}var s=app.Session;EnsureSlots(s.Run.database.rules.slots);
            foreach(var tool in app.input.tools.OfType<TableTool>())tool.RefreshData();var ids=new HashSet<string>(s.Run.inventory.Select(i=>i.id));
            foreach(var key in objects.Keys.Where(id=>!ids.Contains(id)).ToArray()){objects[key].gameObject.SetActive(false);Destroy(objects[key].gameObject);objects.Remove(key);}
            foreach(var item in s.Run.inventory){
                if(!s.Inventory.Visible(item)){if(objects.TryGetValue(item.id,out var hidden))hidden.gameObject.SetActive(false);continue;}
                if(!objects.TryGetValue(item.id,out var view)){view=Instantiate(itemPrefab,canvas.transform,false);view.Bind(app,item.id);objects.Add(item.id,view);}
                view.gameObject.SetActive(true);var p=s.Run.database.Product(item.product);view.icon.sprite=app.catalog.Sprite(p.icon);
                view.label.text=p.name+"\n"+(item.appraised?(p.fake?"FAKE":"AUTHENTIC"):"UNVERIFIED");
                if(app.input.Holding(view))continue;
                view.Rect.localScale=Vector3.one;
                if(item.owner==Owner.Visitor)view.Rect.position=offer.position;
                else if(item.slot>=0){view.Rect.position=slots[item.slot].position;float scale=Mathf.Min(1,(slots[item.slot].rect.width-4)/view.Rect.sizeDelta.x,(slots[item.slot].rect.height-4)/view.Rect.sizeDelta.y);view.Rect.localScale=Vector3.one*scale;}
                else{var r=counter.rect;view.Rect.position=counter.TransformPoint(new Vector3(Mathf.Lerp(r.xMin+50,r.xMax-50,item.x),Mathf.Lerp(r.yMin+40,r.yMax-40,item.y),0));}
            }
        }
        void EnsureSlots(int count)
        {
            if(slots.Length==count)return;var template=slots[0];var next=new RectTransform[count];int columns=count<=6?2:Mathf.CeilToInt(Mathf.Sqrt(count));int rows=Mathf.CeilToInt((float)count/columns);
            for(int i=0;i<count;i++){var rect=Instantiate(template,canvas.transform,false);rect.name="Drawer Slot "+i;rect.sizeDelta=new Vector2(330f/columns-8,275f/rows-8);rect.anchoredPosition=new Vector2(350+(i%columns-(columns-1)/2f)*(330f/columns),-315+((rows-1)/2f-i/columns)*(275f/rows));var label=rect.GetComponentInChildren<Text>();if(label)label.text=(i+1).ToString();next[i]=rect;}
            foreach(var rect in slots){rect.gameObject.SetActive(false);Destroy(rect.gameObject);}slots=next;
        }
    }

}
