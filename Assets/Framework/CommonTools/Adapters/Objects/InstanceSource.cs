using System;
using StarterKit.Features.CommonTools.Instances;
using UnityEngine;

namespace StarterKit.Features.CommonTools.Adapters
{
    // Explicit projection, outside the display object's lifetime. Does not create a second registry.
    public sealed class InstanceSource : MonoBehaviour
    {
        public IInstanceReader Reader { get; private set; }
        public void Bind(IInstanceReader reader) { Reader = reader; }
    }
}
