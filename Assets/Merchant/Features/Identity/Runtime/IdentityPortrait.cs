using UnityEngine;

namespace Merchant.Features.Identity
{
    public sealed class IdentityPortrait:MonoBehaviour
    {
        public GameObject leftEyeScar;
        public void Show(bool scar){if(leftEyeScar)leftEyeScar.SetActive(scar);}
    }
}
