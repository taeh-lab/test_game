using UnityEngine;
using UnityEngine.UI;

namespace Merchant.Features.ShopFoundation
{
    public sealed class IdentityPanelView:MonoBehaviour
    {
        public GameObject review,poster,visitorScar,noticeScar;public Button openPoster,closePoster,examine,allow,refuse;
        public Text nameLabel,feature,notice,history,hint;bool documentOpen;ShopApplication app;
        public bool Blocking=>review.activeSelf||poster.activeSelf;
        public void Bind(ShopApplication app)
        {
            this.app=app;openPoster.onClick.AddListener(OpenPoster);closePoster.onClick.AddListener(ClosePoster);
            examine.onClick.AddListener(()=>app.Execute(()=>app.Session.Identity.Examine()));
            allow.onClick.AddListener(()=>app.Execute(()=>app.Session.Identity.Decide(true)));refuse.onClick.AddListener(()=>app.Execute(()=>app.Session.Identity.Decide(false)));
        }
        public void OpenPoster(){if(app.Session==null||app.SaveBlocked||!app.menus.IsGame)return;documentOpen=true;if(!app.Session.Run.noticeRead)app.Execute(()=>app.Session.Identity.ReadNotice());else app.Refresh();}
        public void ClosePoster(){documentOpen=false;app.Refresh();}
        public bool CloseDocument(){if(!documentOpen)return false;ClosePoster();return true;}
        public void Refresh()
        {
            var s=app.Session;if(s==null||!app.menus.IsGame){documentOpen=false;review.SetActive(false);poster.SetActive(false);return;}
            bool pending=s.Identity.Pending;review.SetActive(pending&&!documentOpen);poster.SetActive(documentOpen);
            var c=s.Visitors.Current;var d=s.Visitors.Decision;
            if(c!=null){nameLabel.text="CLAIMED NAME: "+c.name;feature.text=d?.examined==true?c.feature:"Examine the visitor's eyes.";visitorScar.SetActive(c.scar);}
            examine.interactable=pending&&d?.examined==false&&!app.SaveBlocked;
            allow.interactable=refuse.interactable=pending&&s.Run.noticeRead&&d?.examined==true&&!app.SaveBlocked;
            hint.text=!s.Run.noticeRead?"Read the wanted notice first.":d?.examined!=true?"Examine the visitor.":"Compare the mark, then choose.";
            var n=s.Run.database.notice;notice.text="WANTED: "+n.name+"\n\n"+n.text+"\n\n"+n.mark;noticeScar.SetActive(n.scar);
            history.text="Notice read: "+(s.Run.noticeRead?"YES":"NO")+" / checked "+s.Run.visitor.decisions.FindAll(x=>x.examined).Count+" / allowed "+s.Run.visitor.decisions.FindAll(x=>x.allowed).Count+" / refused "+s.Run.visitor.decisions.FindAll(x=>x.refused).Count;
            if(app.SaveBlocked)history.text+="\nSAVE FAILED — close and retry MENU > SAVE";
            if(review.activeSelf)review.transform.SetAsLastSibling();if(documentOpen)poster.transform.SetAsLastSibling();
        }
    }
}
