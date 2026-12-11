using UnityEngine;
using UnityEngine.UI;

namespace Merchant.ArtTestPacks
{
    public class DocumentView : MonoBehaviour
    {
        public GameObject panel;
        public Text body, pageLabel;
        [TextArea(4, 12)] public string[] pages;
        public PresentationSignal signals;
        int page;
        public bool IsOpen => panel && panel.activeSelf;
        public void Toggle() { if (IsOpen) Close(); else { page = 0; panel.SetActive(true); Render(); signals.Emit("document.opened"); } }
        public void NextPage() { if (pages == null || pages.Length == 0) return; page = (page + 1) % pages.Length; Render(); signals.Emit("document.page/" + page); }
        public void Close() { if (panel) panel.SetActive(false); }
        void Render() { body.text = pages != null && pages.Length > 0 ? pages[page] : ""; pageLabel.text = "FIELD NOTES / " + (page + 1); }
    }
}
