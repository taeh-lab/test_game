using System;
using UnityEngine;
using UnityEngine.UI;

namespace Merchant.Features.Identity
{
    public sealed class IdentityReviewPanel:MonoBehaviour
    {
        public GameObject reviewPanel,posterPanel;
        public Button openPosterButton,reviewPosterButton,posterClose,examineButton,admitButton,refuseButton;
        public Text declaredName,observation,comparisonHint,posterText,ledgerText;
        public IdentityPortrait visitorPortrait,noticePortrait;
        IdentityGame game;IdentityWorkbench workbench;bool posterShown;
        public bool Blocking=>reviewPanel.activeSelf||posterPanel.activeSelf;
        public bool PosterOpen=>posterShown;
        void Start()
        {
            openPosterButton.onClick.AddListener(OpenPoster);reviewPosterButton.onClick.AddListener(OpenPoster);posterClose.onClick.AddListener(ClosePoster);
            examineButton.onClick.AddListener(Examine);admitButton.onClick.AddListener(Admit);refuseButton.onClick.AddListener(Refuse);
        }
        void OnDestroy()
        {
            if(openPosterButton)openPosterButton.onClick.RemoveListener(OpenPoster);if(reviewPosterButton)reviewPosterButton.onClick.RemoveListener(OpenPoster);if(posterClose)posterClose.onClick.RemoveListener(ClosePoster);
            if(examineButton)examineButton.onClick.RemoveListener(Examine);if(admitButton)admitButton.onClick.RemoveListener(Admit);if(refuseButton)refuseButton.onClick.RemoveListener(Refuse);
        }
        public void Render(IdentityGame current,IdentityWorkbench controller)
        {
            game=current;workbench=controller;
            if(game?.Model==null||workbench.InputBlocked){Hide();openPosterButton.interactable=false;return;}
            openPosterButton.interactable=!game.StorageBlocked&&!workbench.IsInspecting&&game.Model.DraggingId==null;
            var person=game.CurrentIdentity;
            bool review=game.EntryPending&&!posterShown;
            reviewPanel.SetActive(review);posterPanel.SetActive(posterShown);
            if(person!=null){
                declaredName.text="CLAIMED NAME: "+person.declaredName;
                observation.text=game.VisitorExamined?person.observedFeature:"Examine the visitor's eyes and compare the wanted notice.";
                visitorPortrait.Show(person.leftEyeScar);
            }
            examineButton.interactable=review&&!game.VisitorExamined&&!game.StorageBlocked;
            admitButton.interactable=refuseButton.interactable=review&&game.CanDecideEntry;
            comparisonHint.text=!game.PosterRead?"Read the wanted poster first.":!game.VisitorExamined?"Examine the visitor before deciding.":"Compare the mark yourself. A claimed name is not proof.";
            posterText.text="WANTED: "+game.NoticeName+"\n\n"+game.NoticeDescription+"\n\nMARK: "+game.NoticeMark;
            noticePortrait.Show(game.NoticeScar);
            ledgerText.text="Notice read: "+(game.PosterRead?"YES":"NO")+" / examined "+game.ExaminedCount+" / allowed "+game.AllowedCount+" / refused "+game.RefusedCount+
                (game.StorageBlocked?"\nSAVE FAILED: close and retry MENU > SAVE.":"");
            if(review)reviewPanel.transform.SetAsLastSibling();if(posterShown)posterPanel.transform.SetAsLastSibling();
        }
        public void Hide(){posterShown=false;reviewPanel.SetActive(false);posterPanel.SetActive(false);}
        void OpenPoster()
        {
            if(game?.Model==null||workbench.InputBlocked||game.StorageBlocked)return;
            posterShown=true;
            if(!game.PosterRead)workbench.IdentityChange(game.ReadNotice(),"identity.notice_read",JsonUtility.ToJson(new Payload{noticeId=game.NoticeId}),"Wanted notice read");
            else workbench.RefreshIdentity();
        }
        public void ClosePoster(){posterShown=false;if(workbench)workbench.RefreshIdentity();else posterPanel.SetActive(false);}
        void Examine()
        {
            if(game?.CurrentIdentity==null)return;
            var payload=CurrentPayload("examined");
            workbench.IdentityChange(game.ExamineVisitor(),"identity.examined",JsonUtility.ToJson(payload),"Visitor feature observed");
        }
        void Admit()=>Decide(true);
        void Refuse()=>Decide(false);
        void Decide(bool admit)
        {
            if(game?.CurrentIdentity==null)return;
            var payload=CurrentPayload(admit?"allow":"refuse");
            var r=game.DecideEntry(admit);
            workbench.IdentityChange(r,admit?"identity.entry_allowed":"identity.entry_refused",JsonUtility.ToJson(payload),admit?"Entry allowed. You may now trade.":"Entry refused. Visitor departed without a transaction.");
        }
        Payload CurrentPayload(string decision)=>new Payload{noticeId=game.NoticeId,customerId=game.CurrentIdentity.customerId,
            visitKey=game.CurrentVisitKey,decision=decision,matchesNotice=game.CurrentIdentity.wantedNoticeId==game.NoticeId};
        [Serializable]sealed class Payload{public string noticeId,customerId,visitKey,decision;public bool matchesNotice;}
    }
}
