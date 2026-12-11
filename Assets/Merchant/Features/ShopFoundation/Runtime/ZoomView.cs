using System.Collections.Generic;
using System.Linq;
using Merchant.Features.ShopFoundation.Domain;
using UnityEngine;
using UnityEngine.UI;

namespace Merchant.Features.ShopFoundation
{
    public sealed class ZoomView:MonoBehaviour
    {
        public ShopApplication app;public GameObject panel;public Image image;public Text text;public Button close;
        public bool Blocking { get; private set; }
        public void Show(string id,double zoom,bool result)
        {
            var item=app.Session.Inventory.Find(id);if(item==null)return;var p=app.Session.Run.database.Product(item.product);
            Blocking=result;panel.SetActive(true);image.sprite=app.catalog.Sprite(p.icon);float size=(float)(100*zoom);image.rectTransform.sizeDelta=new Vector2(size,size);
            ((RectTransform)panel.transform).sizeDelta=new Vector2(400+size,Mathf.Max(330,size+100));
            text.rectTransform.anchoredPosition=new Vector2(40+size/2,20);((RectTransform)close.transform).anchoredPosition=new Vector2(0,-Mathf.Max(330,size+100)/2+25);
            text.text=p.name+"\n"+(item.appraised?(p.fake?"COUNTERFEIT":"AUTHENTIC")+"\n"+p.finding+"\nSale "+item.sell+" G":"Claimed "+p.claimed+" G\nMove/drop the lens here to verify.");
            close.gameObject.SetActive(result);panel.transform.SetAsLastSibling();
        }
        public void Hide(){Blocking=false;panel.SetActive(false);}
    }

}
