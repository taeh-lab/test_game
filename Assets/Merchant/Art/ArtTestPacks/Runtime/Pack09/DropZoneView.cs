using UnityEngine;
using UnityEngine.UI;

namespace Merchant.ArtTestPacks
{
    public class DropZoneView : MonoBehaviour
    {
        public string zoneId = "table";
        public bool acceptsInput = true;
        public bool singleItem;
        public RectTransform content;
        public Image border;
        public Color resting = new Color(.22f, .28f, .28f), available = new Color(.38f, .58f, .49f);
        public bool CanReceive(DraggableView item)
        {
            if (!acceptsInput || !content) return false;
            if (!singleItem) return true;
            for (int i = 0; i < content.childCount; i++)
                if (content.GetChild(i).GetComponent<DraggableView>() is DraggableView other && other != item) return false;
            return true;
        }
        public void Highlight(bool value) { if (border) border.color = value ? available : resting; }
        void OnDisable() { Highlight(false); }
    }
}
