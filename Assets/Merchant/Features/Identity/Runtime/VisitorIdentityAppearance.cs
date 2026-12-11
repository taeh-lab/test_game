using UnityEngine;

namespace Merchant.Features.Identity
{
    public sealed class VisitorIdentityAppearance:MonoBehaviour
    {
        public GameObject leftEyeScar;
        public bool HasLeftEyeScar=>leftEyeScar&&leftEyeScar.activeSelf;
    }
}
