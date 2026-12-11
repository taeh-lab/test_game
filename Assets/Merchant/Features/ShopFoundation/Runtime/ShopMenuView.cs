using System.Linq;
using Merchant.Features.ShopFoundation.Domain;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Merchant.Features.ShopFoundation
{
    public sealed class ShopMenuView:MonoBehaviour
    {
        public GameObject title,pause,settings,relics,confirm;public Button newRun,continueRun,difficulty,relicsOpen,settingsOpen,recover,menu;
        public Button resume,save,returnTitle,pauseSettings,settingsBack,relicsBack,confirmYes,confirmNo,volumeDown,volumeUp,previousPage,nextPage,unequip;
        public Text titleInfo,pauseInfo,volumeLabel,confirmation;public Transform relicRows;public RelicRowView relicPrefab;
        public ProgressionPanelBase progression;
        public string SelectedDifficultyId=>app?app.catalog.database.difficulties[difficultyIndex].id:null;
        ShopApplication app;string screen="title",returnScreen="title",confirmKind;int difficultyIndex,page;float volume;
        public bool IsGame=>screen=="game";public bool GameVisible=>app&&app.Session!=null&&screen!="title"&&screen!="relics"&&screen!="progression";
        public void Bind(ShopApplication app)
        {
            this.app=app;difficultyIndex=Mathf.Max(0,app.catalog.database.difficulties.FindIndex(d=>d.id==app.catalog.database.rules.defaultDifficulty));
            newRun.onClick.AddListener(RequestNew);continueRun.onClick.AddListener(()=>{if(app.ContinueRun())Show("game");else Refresh();});
            difficulty.onClick.AddListener(()=>{difficultyIndex=(difficultyIndex+1)%app.catalog.database.difficulties.Count;Refresh();});
            settingsOpen.onClick.AddListener(()=>OpenSettings());relicsOpen.onClick.AddListener(()=>OpenProgression(false));recover.onClick.AddListener(()=>Ask("backup"));
            menu.onClick.AddListener(()=>Show("pause"));resume.onClick.AddListener(()=>Show("game"));save.onClick.AddListener(()=>{app.Save();Refresh();});returnTitle.onClick.AddListener(ReturnTitle);pauseSettings.onClick.AddListener(OpenSettings);
            settingsBack.onClick.AddListener(()=>Show(returnScreen));relicsBack.onClick.AddListener(()=>Show("title"));confirmYes.onClick.AddListener(Confirm);confirmNo.onClick.AddListener(()=>Show(returnScreen));
            previousPage.onClick.AddListener(()=>{page=Mathf.Max(0,page-1);Refresh();});nextPage.onClick.AddListener(()=>{page++;Refresh();});unequip.onClick.AddListener(()=>app.ProfileAction(s=>s.UnequipAll()));
            volume=PlayerPrefs.GetFloat("MerchantPrototype_v1_MasterVolume",1);AudioListener.volume=volume;
            volumeDown.onClick.AddListener(()=>SetVolume(volume-.1f));volumeUp.onClick.AddListener(()=>SetVolume(volume+.1f));Show("title");
        }
        void SetVolume(float value){volume=Mathf.Clamp01(value);AudioListener.volume=volume;PlayerPrefs.SetFloat("MerchantPrototype_v1_MasterVolume",volume);PlayerPrefs.Save();Refresh();}
        void OpenSettings(){returnScreen=screen;Show("settings");}
        public void RequestNew(){if(app.Document==null)return;if(app.Document.run!=null)Ask("new");else Begin();}
        void Ask(string action){confirmKind=action;returnScreen=screen;Show("confirm");}
        void Confirm(){if(confirmKind=="new")Begin();else{if(app.Store.Recover())app.LoadProfile();Show("title");}}
        void Begin(){OpenProgression(true);}
        void Launch(){if(app.NewRun(app.catalog.database.difficulties[difficultyIndex].id))Show("game");else{progression?.Refresh();}}
        void OpenProgression(bool starting)
        {
            if(!progression){Launch();return;}
            if(app.Session!=null){if(!app.Save())return;if(!app.LoadProfile()){Show("title");return;}}
            Show("progression");progression.Open(app,starting?(System.Action)Launch:()=>Show("title"),()=>Show("title"),starting);
        }
        public void ReturnTitle(){if(app.Session!=null&&!app.Save()){Show("pause");return;}app.LoadProfile();Show("title");}
        void Show(string next){screen=next;if(next!="progression")progression?.Close();app.CancelInteraction();}
        void Update()
        {
            if(!app||Keyboard.current==null||!Keyboard.current.escapeKey.wasPressedThisFrame)return;
            if(IsGame){if(app.identity.CloseDocument())return;if(app.zoom.Blocking||app.Session?.Inventory.Dragging!=null){app.CancelInteraction();return;}Show("pause");}
            else if(screen=="pause")Show("game");else if(screen=="settings"||screen=="confirm")Show(returnScreen);else if(screen=="relics"||screen=="progression")Show("title");
        }
        public void Refresh()
        {
            title.SetActive(screen=="title");pause.SetActive(screen=="pause");settings.SetActive(screen=="settings");relics.SetActive(screen=="relics");confirm.SetActive(screen=="confirm");menu.gameObject.SetActive(IsGame);
            newRun.interactable=app.Document!=null;continueRun.interactable=app.Document?.run!=null;recover.interactable=app.Store!=null&&app.Store.HasBackup;
            save.interactable=returnTitle.interactable=app.Session?.Stable==true;
            pauseInfo.text=app.SaveBlocked?"SAVE FAILED: "+app.Store.Error:app.Session?.Stable==true?"Safe checkpoint ready. "+app.Status:"Finish the current visitor, then save.";
            volumeLabel.text="MASTER VOLUME / "+Mathf.RoundToInt(volume*100)+"%";
            confirmation.text=confirmKind=="backup"?"Restore the previous backup?\nCurrent file will be preserved.":"Replace the current run?\nInheritance and owned relics stay.";
            var data=app.catalog.database;var diff=data.difficulties[difficultyIndex];difficulty.GetComponentInChildren<Text>().text="DIFFICULTY: "+diff.name;
            var profile=app.Document?.profile;titleInfo.text="Inheritance "+(profile?.points??0)+" P\nCSV rules / new runs only\n"+app.Status;
            if(profile!=null)try{var sources=profile.equippedRelics.Select(r=>"relic."+r).Concat(new[]{"difficulty."+diff.id});var numbers=new NumberRules(data,sources,ProgressionRules.Capture(profile,data));
                titleInfo.text+="\nNext start "+numbers.Value("starting_gold",data.rules.startingGold)+" G / living cost "+numbers.Value("living_cost",data.rules.livingCost)+" G\nCapacity "+ProgressionRules.UsedCapacity(profile,data)+" / "+data.rules.equipLimit;
            }catch(System.Exception e){titleInfo.text+="\n"+e.Message;newRun.interactable=false;}
            if(screen=="relics")RefreshRelics();
            if(screen=="progression")progression?.Refresh();
        }
        void RefreshRelics()
        {
            foreach(Transform child in relicRows){child.gameObject.SetActive(false);Destroy(child.gameObject);}var data=app.catalog.database;var profile=app.Document?.profile;
            page=Mathf.Clamp(page,0,Mathf.Max(0,(data.relics.Count-1)/4));previousPage.interactable=page>0;nextPage.interactable=(page+1)*4<data.relics.Count;
            foreach(var pair in data.relics.Skip(page*4).Take(4).Select((r,i)=>new{row=r,index=i})){
                var view=Instantiate(relicPrefab,relicRows,false);((RectTransform)view.transform).anchoredPosition=new Vector2(0,190-pair.index*110);string id=pair.row.id;
                view.label.text=pair.row.name+" / "+pair.row.cost+" P\n"+string.Join(", ",data.modifiers.Where(m=>m.source=="relic."+id).Select(m=>m.stat+" "+m.operation+" "+m.value.ToString(System.Globalization.CultureInfo.InvariantCulture)));
                bool owned=profile!=null&&profile.ownedRelics.Contains(id),equipped=profile!=null&&profile.equippedRelics.Contains(id);
                view.buy.interactable=profile!=null&&!owned&&profile.points>=pair.row.cost;view.equip.interactable=owned;
                view.equip.GetComponentInChildren<Text>().text=equipped?"UNEQUIP":"EQUIP";view.buy.onClick.AddListener(()=>app.ProfileAction(s=>s.Buy(id)));view.equip.onClick.AddListener(()=>app.ProfileAction(s=>s.Toggle(id)));
            }
        }
    }
}
