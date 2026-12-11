using UnityEngine;
using UnityEngine.UI;

namespace Merchant.ArtTestPacks
{
    public class BackdropView : MonoBehaviour
    {
        public Image target;
        public Sprite[] variants;
        public int index;
        public void SetVariant(int value) { if (!target || variants == null || variants.Length == 0) return; index = Mathf.Clamp(value, 0, variants.Length - 1); target.sprite = variants[index]; }
        public void Next() { SetVariant((index + 1) % Mathf.Max(1, variants.Length)); }
    }
}
