using UnityEngine;
using UnityEngine.UI;

namespace StarterKit.Features.Saving.UI
{
    public sealed class SaveWidget : MonoBehaviour
    {
        public SaveSource source;
        public Button save, load, recover;
        public Text status;
        void OnEnable()
        {
            save.onClick.AddListener(Save); load.onClick.AddListener(Load); recover.onClick.AddListener(Recover);
            if (source) source.Changed += Refresh; Refresh();
        }
        void OnDisable()
        {
            save.onClick.RemoveListener(Save); load.onClick.RemoveListener(Load); recover.onClick.RemoveListener(Recover);
            if (source) source.Changed -= Refresh;
        }
        void Save() => source.Save(); void Load() => source.Load(); void Recover() => source.Recover();
        public void Refresh()
        {
            var endpoint = source ? source.Endpoint : null;
            save.interactable = load.interactable = recover.interactable = endpoint != null;
            if (status) status.text = endpoint == null ? "SOURCE NOT BOUND" : source.LastCode + " / FILE REV " + endpoint.Stamp.Revision +
                " / MEMORY " + endpoint.MemoryVersion + (endpoint.RequiresLoad ? " / LOAD REQUIRED" : "");
        }
    }
}
