using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace StarterKit.Features.CommonTools.Instances
{
    public interface IInstanceIds { string Next(); }
    public sealed class GuidInstanceIds : IInstanceIds { public string Next() => Guid.NewGuid().ToString("N"); }
    public sealed class ItemInstance
    {
        public string Id { get; }
        public string DefinitionId { get; }
        public string OwnerId { get; }
        public long Revision { get; }
        internal ItemInstance(string id, string definition, string owner, long revision)
        { Id = id; DefinitionId = definition; OwnerId = owner; Revision = revision; }
    }
    public readonly struct InstanceResult
    {
        public readonly bool Success;
        public readonly string Code;
        public readonly ItemInstance Item;
        InstanceResult(bool success, string code, ItemInstance item) { Success = success; Code = code; Item = item; }
        public static InstanceResult No(string code) => new InstanceResult(false, code, null);
        public static InstanceResult Yes(ItemInstance item) => new InstanceResult(true, "ok", item);
    }
    public interface IInstanceReader
    {
        long Version { get; }
        bool Find(string id, out ItemInstance item);
        IReadOnlyDictionary<string, ItemInstance> Capture();
    }
    // Identity and ownership only. No price, slots, transforms, gameplay effects or file IO.
    // Single application thread. Definition lookup / ID generation must not mutate external state.
    public sealed class InstanceRegistry : IInstanceReader
    {
        readonly Dictionary<string, ItemInstance> items = new Dictionary<string, ItemInstance>(StringComparer.Ordinal);
        readonly HashSet<string> issued = new HashSet<string>(StringComparer.Ordinal);
        readonly IInstanceIds ids; readonly Func<string, bool> definitionExists;
        readonly int maximumLive, maximumIssued;
        bool busy;
        public long Version { get; private set; }
        public event Action Changed;
        public event Action<Exception> ObserverFailed;
        public InstanceRegistry(Func<string, bool> definitionExists, IInstanceIds ids = null, int maximumLive = 10000, int maximumIssued = 100000)
        {
            this.definitionExists = definitionExists ?? throw new ArgumentNullException(nameof(definitionExists));
            this.ids = ids ?? new GuidInstanceIds();
            if (maximumLive < 1 || maximumIssued < maximumLive) throw new ArgumentOutOfRangeException(nameof(maximumLive));
            this.maximumLive = maximumLive; this.maximumIssued = maximumIssued;
        }
        public bool Find(string id, out ItemInstance item) { item = null; return id != null && items.TryGetValue(id, out item); }
        public IReadOnlyDictionary<string, ItemInstance> Capture() => new ReadOnlyDictionary<string, ItemInstance>(new Dictionary<string, ItemInstance>(items, StringComparer.Ordinal));
        // Detached workspace/checkpoint: immutable records are shared; mutable collections are copied.
        // Events are not copied. ID provider is shared (GUID allocation may advance on an aborted candidate).
        public string[] IssuedIds() => new List<string>(issued).ToArray();

        // Build a detached registry. Never partially restore the live model.
        public static InstanceRegistry Restore(Func<string, bool> exists, IEnumerable<string> history,
            IEnumerable<(string id, string definition, string owner, long revision)> records, long version)
        {
            var result = new InstanceRegistry(exists);
            foreach (var id in history)
                if (string.IsNullOrWhiteSpace(id) || result.issued.Count >= result.maximumIssued || !result.issued.Add(id))
                    throw new ArgumentException("Invalid issued ID history");
            foreach (var r in records)
            {
                if (!result.issued.Contains(r.id) || !exists(r.definition) || string.IsNullOrWhiteSpace(r.owner)
                    || r.revision < 0 || r.revision >= version || result.items.Count >= result.maximumLive)
                    throw new ArgumentException("Invalid instance");
                result.items.Add(r.id, new ItemInstance(r.id, r.definition, r.owner, r.revision));
            }
            if (version < result.issued.Count) throw new ArgumentException("Invalid registry version");
            result.Version = version;
            return result;
        }

        public InstanceRegistry Fork()
        {
            if (busy) throw new InvalidOperationException("Cannot fork during a command/notification.");
            var copy = new InstanceRegistry(definitionExists, ids, maximumLive, maximumIssued);
            foreach (var pair in items) copy.items.Add(pair.Key, pair.Value);
            foreach (var id in issued) copy.issued.Add(id);
            copy.Version = Version; return copy;
        }
        InstanceResult Execute(Func<InstanceResult> action)
        {
            if (busy) return InstanceResult.No("busy"); busy = true;
            try
            {
                var result = action();
                if (result.Success && Changed != null) foreach (Action handler in Changed.GetInvocationList())
                    try { handler(); } catch (Exception e) { if (ObserverFailed != null) foreach (Action<Exception> observer in ObserverFailed.GetInvocationList()) try { observer(e); } catch { } }
                return result;
            }
            catch (OverflowException) { return InstanceResult.No("version_overflow"); }
            catch { return InstanceResult.No("instance_error"); }
            finally { busy = false; }
        }
        public InstanceResult Create(string definitionId, string ownerId) => Execute(() =>
        {
            if (string.IsNullOrWhiteSpace(definitionId) || string.IsNullOrWhiteSpace(ownerId)) return InstanceResult.No("invalid_identity");
            if (!definitionExists(definitionId)) return InstanceResult.No("unknown_definition");
            if (items.Count >= maximumLive || issued.Count >= maximumIssued) return InstanceResult.No("instance_limit");
            long next = checked(Version + 1); string id = ids.Next();
            if (string.IsNullOrWhiteSpace(id) || issued.Contains(id)) return InstanceResult.No("invalid_or_reused_id");
            var item = new ItemInstance(id, definitionId, ownerId, 0);
            items.Add(id, item); issued.Add(id); Version = next; return InstanceResult.Yes(item);
        });
        InstanceResult Check(string id, string expectedOwner, long expectedRevision)
        {
            if (!Find(id, out var item)) return InstanceResult.No("instance_missing");
            if (item.Revision != expectedRevision) return InstanceResult.No("stale_instance");
            if (item.OwnerId != expectedOwner) return InstanceResult.No("owner_mismatch");
            return InstanceResult.Yes(item);
        }
        // Expected owner is a consistency check, not authentication. Caller owns permission policy.
        public InstanceResult Transfer(string id, string expectedOwner, long expectedRevision, string newOwner) => Execute(() =>
        {
            if (string.IsNullOrWhiteSpace(newOwner)) return InstanceResult.No("invalid_owner");
            var valid = Check(id, expectedOwner, expectedRevision); if (!valid.Success) return valid;
            if (valid.Item.OwnerId == newOwner) return InstanceResult.No("same_owner");
            long next = checked(Version + 1); var item = new ItemInstance(id, valid.Item.DefinitionId, newOwner, checked(valid.Item.Revision + 1));
            items[id] = item; Version = next; return InstanceResult.Yes(item);
        });
        public InstanceResult Remove(string id, string expectedOwner, long expectedRevision) => Execute(() =>
        {
            var valid = Check(id, expectedOwner, expectedRevision); if (!valid.Success) return valid;
            long next = checked(Version + 1); items.Remove(id); Version = next; return valid;
        });
    }
}
