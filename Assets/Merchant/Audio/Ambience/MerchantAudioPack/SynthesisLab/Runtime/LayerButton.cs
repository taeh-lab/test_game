using UnityEngine;

namespace Merchant.AudioSynthesisLab
{
    public class LayerButton : MonoBehaviour
    {
        public AudioLab lab;
        public int index;
        public void Toggle() { lab.ToggleLayer(index); }
    }
}
