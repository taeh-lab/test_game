using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Merchant.ArtTestPacks
{
    public class UiHint : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [TextArea] public string message;
        public Text output;
        public void OnPointerEnter(PointerEventData e) { if (output) output.text = message; }
        public void OnPointerExit(PointerEventData e) { if (output && output.text == message) output.text = ""; }
        void OnDisable() { OnPointerExit(null); }
    }
}
