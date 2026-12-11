using System;
using UnityEngine;

namespace Merchant.Features.ShopFoundation
{
    public abstract class ProgressionPanelBase : MonoBehaviour
    {
        public abstract void Open(ShopApplication app, Action confirm, Action cancel, bool startingRun);
        public abstract void Close();
        public abstract void Refresh();
    }
}
