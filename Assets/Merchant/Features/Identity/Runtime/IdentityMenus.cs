using System;
using System.IO;
using Merchant.Features.DayCycle;
using Merchant.Features.Appraisal;
using Merchant.Features.GameFlow;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Merchant.Features.Identity
{
    public sealed class IdentityMenus : MonoBehaviour
    {
        public IdentityWorkbench workbench;
        public ProgressionSettings progression;
        public AppraisalCatalog catalog;
        public IdentityCatalog identityCatalog;
        public GameObject titlePanel,pausePanel,settingsPanel,confirmPanel;
        public Button titleNew,titleContinue,titleSettings,titleBackup,titlePerk;
        public Button menuButton,pauseResume,pauseSave,pauseSettings,pauseTitle,settingsBack,confirmYes,confirmNo;
        public Button resultNew,resultTitle;
        public Text titleInfo,pauseInfo,notice,volumeLabel,confirmText;
        public Slider volumeSlider;
        IdentityGame game;
        string screen="title",settingsReturn="title",confirmReturn="title";
        const string VolumeKey="MerchantPrototype_v1_MasterVolume";

        void Start()
        {
            try {
                game=new IdentityGame(new LocalGameStore(Path.Combine(Application.persistentDataPath,"MerchantIdentity-v1")),
                    workbench.settings,progression,workbench.layout.slots.Length,catalog,identityCatalog);
            }catch(Exception e){notice.text="Setup error: "+e.Message;titleNew.interactable=titleContinue.interactable=false;return;}
            titleNew.onClick.AddListener(RequestNew);titleContinue.onClick.AddListener(Continue);titleSettings.onClick.AddListener(OpenSettings);
            titleBackup.onClick.AddListener(RequestBackup);titlePerk.onClick.AddListener(BuyPerk);
            menuButton.onClick.AddListener(Pause);pauseResume.onClick.AddListener(Resume);pauseSave.onClick.AddListener(Save);
            pauseSettings.onClick.AddListener(OpenSettings);pauseTitle.onClick.AddListener(ReturnTitle);settingsBack.onClick.AddListener(CloseSettings);
            confirmYes.onClick.AddListener(Confirm);confirmNo.onClick.AddListener(CancelConfirm);
            resultNew.onClick.AddListener(RequestNew);resultTitle.onClick.AddListener(ReturnTitle);
            float volume=Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKey,1));AudioListener.volume=volume;volumeSlider.SetValueWithoutNotify(volume);
            SetVolumeLabel(volume);volumeSlider.onValueChanged.AddListener(ChangeVolume);Title();
        }
        void Update()
        {
            if(game==null)return;
            bool ended=screen=="game"&&workbench.Session!=null&&workbench.Session.Phase==DayPhase.Ended;
            resultNew.gameObject.SetActive(ended);resultTitle.gameObject.SetActive(ended);
            resultNew.interactable=!game.StorageBlocked;resultTitle.interactable=!game.StorageBlocked;
            menuButton.gameObject.SetActive(screen=="game");
            if(Keyboard.current==null||!Keyboard.current.escapeKey.wasPressedThisFrame)return;
            if(screen=="settings")CloseSettings();else if(screen=="confirm")CancelConfirm();else if(screen=="pause")Resume();
            else if(screen=="game") {if(workbench.TryCloseIdentityDocument())return;if(workbench.IsInspecting||workbench.IsDragging)workbench.Cancel();else Pause();}
        }
        void Panels(string next)
        {
            screen=next;titlePanel.SetActive(next=="title");pausePanel.SetActive(next=="pause");
            settingsPanel.SetActive(next=="settings");confirmPanel.SetActive(next=="confirm");
        }
        void Title()
        {
            workbench.Detach();game.ReloadProfile();workbench.layout.canvas.enabled=false;workbench.SetBlocked(true);Panels("title");RefreshTitle();
        }
        void RefreshTitle()
        {
            titleNew.interactable=game.Loaded;titleContinue.interactable=game.CanContinue;
            titleBackup.interactable=game.HasBackup;
            titlePerk.interactable=game.Loaded&&!game.HasStarterPerk&&game.Points>=game.PerkCost;
            titlePerk.GetComponentInChildren<Text>().text=game.HasStarterPerk?"STARTER BONUS OWNED":"BUY STARTER BONUS / "+game.PerkCost+" P";
            titleInfo.text="Inheritance: "+game.Points+" P\nStarter bonus: "+(game.HasStarterPerk?"+"+game.PerkBonus+" G on NEW runs":"not owned")+
                "\n"+(game.CanContinue?"Saved run available":game.HasRun?"Saved run settings differ":"No saved run yet");
            notice.text=game.Error??"Autosave after completed interactions. Settings persist separately.";
        }
        void EnterGame()
        {
            workbench.Bind(game);workbench.layout.canvas.enabled=true;Panels("game");workbench.SetBlocked(false);notice.text="";
        }
        void RequestNew()
        {
            if(game==null||!game.Loaded)return;
            if(!game.HasRun){StartNew();return;}
            confirmReturn=screen;confirmText.text="Start a NEW RUN?\nThe current run will be replaced.\nInheritance points and owned bonus stay.";
            confirmAction="new";workbench.SetBlocked(true);Panels("confirm");
        }
        string confirmAction;
        void RequestBackup()
        {
            if(!game.HasBackup)return;confirmReturn=screen;confirmAction="backup";
            confirmText.text="Restore the previous backup?\nProgress and points return to that earlier checkpoint.\nThe current file is preserved separately.";
            Panels("confirm");
        }
        void Confirm()
        {
            if(confirmAction=="new")StartNew();
            else {if(game.RestoreBackup())Title();else{Panels("title");RefreshTitle();}}
        }
        void CancelConfirm()
        {
            Panels(confirmReturn);
            if(confirmReturn=="game")workbench.SetBlocked(false);
        }
        void StartNew()
        {
            workbench.Detach();
            if(game.NewRun())EnterGame();else{Panels("title");workbench.layout.canvas.enabled=false;RefreshTitle();}
        }
        void Continue()
        {
            workbench.Detach();game.ReloadProfile();
            if(game.Continue())EnterGame();else{Panels("title");RefreshTitle();}
        }
        void Pause()
        {
            if(workbench.Session==null)return;workbench.SetBlocked(true);Panels("pause");
            pauseInfo.text=game.Stable?"Save checkpoint ready":"Finish the current customer before saving or returning to title.";
            pauseSave.interactable=game.Stable;pauseTitle.interactable=game.Stable;
            if(game.StorageBlocked)pauseInfo.text="Save failed. Retry SAVE before another action.\n"+game.Error;
        }
        void Resume(){if(workbench.Session==null)return;Panels("game");workbench.SetBlocked(false);}
        void Save(){pauseInfo.text=workbench.SaveNow()?"Saved.":"Save failed: "+game.Error;}
        void ReturnTitle()
        {
            if(workbench.Session==null){Title();return;}
            if(!game.Stable||!workbench.SaveNow()){Pause();return;}Title();
        }
        void BuyPerk(){game.BuyStarterPerk();RefreshTitle();}
        void OpenSettings(){settingsReturn=screen;workbench.SetBlocked(true);Panels("settings");}
        void CloseSettings(){Panels(settingsReturn);if(settingsReturn=="game")workbench.SetBlocked(false);}
        void ChangeVolume(float value){value=Mathf.Clamp01(value);AudioListener.volume=value;PlayerPrefs.SetFloat(VolumeKey,value);PlayerPrefs.Save();SetVolumeLabel(value);}
        void SetVolumeLabel(float value){volumeLabel.text="MASTER VOLUME / "+Mathf.RoundToInt(value*100)+"%";}
    }
}
