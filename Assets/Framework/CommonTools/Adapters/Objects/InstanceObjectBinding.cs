using StarterKit.Features.CommonTools.Instances;
using StarterKit.Features.ObjectManipulation;
using UnityEngine;

namespace StarterKit.Features.CommonTools.Adapters
{
    // Mapping, not identity creation. Destroying/closing a view never removes the domain item.
    public sealed class InstanceObjectBinding : MonoBehaviour
    {
        public InstanceSource source;
        public ManipulableObject input;
        [SerializeField] string instanceId;
        public string InstanceId => instanceId;
        public bool TryRead(out ItemInstance item) { item = null; return source && source.Reader != null && source.Reader.Find(instanceId, out item); }
        public bool Bind(string id, InstanceSource source, ManipulationContext context)
        {
            if (!input || !source || source.Reader == null || !source.Reader.Find(id, out _)) return false;
            this.source = source; instanceId = id;
            input.Bind("instance/" + id, context); return true;
        }
    }
}
