using System;
using System.Collections.Generic;
using System.Linq;

namespace Merchant.Features.ShopFoundation.Domain
{
    [Serializable] public sealed class ProgressionNodeRow
    {
        public string id, name, description, relic;
        public string[] prerequisites = Array.Empty<string>();
        public int maxLevel = 1, cost, capacity, x, y;
    }
    [Serializable] public sealed class NodeRank { public string id; public int level; }
    [Serializable] public sealed class SourceLevel { public string source; public int level = 1; }

    public static class ProgressionRules
    {
        public static IEnumerable<ProgressionNodeRow> Nodes(ShopDatabase data) => data.progressionNodes ?? Enumerable.Empty<ProgressionNodeRow>();
        public static int Level(ProfileState profile, ProgressionNodeRow node, ShopDatabase data)
        {
            var rank = profile.nodeRanks?.FirstOrDefault(r => r.id == node.id);
            if (rank != null) return rank.level;
            if (!string.IsNullOrEmpty(node.relic) && profile.ownedRelics.Contains(node.relic)) return 1;
            // Grandfather existing ownership; it never costs points again.
            if (string.IsNullOrEmpty(node.relic) && node.prerequisites.Length == 0 &&
                Nodes(data).Any(n => !string.IsNullOrEmpty(n.relic) && profile.ownedRelics.Contains(n.relic))) return 1;
            return 0;
        }
        public static int RelicLevel(ProfileState profile, string id, ShopDatabase data)
        {
            var node = Nodes(data).FirstOrDefault(n => n.relic == id);
            return node == null ? 1 : Level(profile, node, data);
        }
        public static int UsedCapacity(ProfileState profile, ShopDatabase data) => profile.equippedRelics.Sum(id =>
            Nodes(data).FirstOrDefault(n => n.relic == id)?.capacity ?? 1);
        public static List<SourceLevel> Capture(ProfileState profile, ShopDatabase data) => profile.equippedRelics.Select(id =>
            new SourceLevel { source = "relic." + id, level = RelicLevel(profile, id, data) }).ToList();
        public static int Cost(ProgressionNodeRow node, int currentLevel)
        {
            long value = (long)node.cost * (currentLevel + 1);
            if (value < 0 || value > int.MaxValue) throw new ArgumentException("Progression cost overflow");
            return (int)value;
        }
        public static void ValidateProfile(ProfileState profile,ShopDatabase data)
        {
            foreach(var rank in profile.nodeRanks??Enumerable.Empty<NodeRank>())
            {
                var node=Nodes(data).FirstOrDefault(n=>n.id==rank.id);
                if(node!=null&&rank.level>node.maxLevel)throw new ArgumentException("Node rank exceeds current maximum: "+rank.id);
            }
        }
        public static void Validate(ShopDatabase data)
        {
            var nodes = Nodes(data).ToArray();
            if (nodes.Any(n => n == null || string.IsNullOrWhiteSpace(n.id) || string.IsNullOrWhiteSpace(n.name) ||
                n.prerequisites == null || n.maxLevel < 1 || n.maxLevel > 16 || n.cost < 0 || n.capacity < 0 || n.capacity > 8 ||
                n.x < -8 || n.x > 8 || n.y < -8 || n.y > 8 ||
                (!string.IsNullOrEmpty(n.relic) && (!data.relics.Any(r => r.id == n.relic) || n.capacity < 1))))
                throw new ArgumentException("Invalid progression node");
            if (nodes.Select(n => n.id).Distinct().Count() != nodes.Length ||
                nodes.Where(n => !string.IsNullOrEmpty(n.relic)).Select(n => n.relic).Distinct().Count() != nodes.Count(n => !string.IsNullOrEmpty(n.relic)))
                throw new ArgumentException("Duplicate node/relic mapping");
            var visiting = new HashSet<string>();var visited = new HashSet<string>();
            void Visit(ProgressionNodeRow node)
            {
                if (visited.Contains(node.id)) return;
                if (!visiting.Add(node.id)) throw new ArgumentException("Cyclic progression graph");
                if (node.prerequisites.Distinct().Count() != node.prerequisites.Length) throw new ArgumentException("Duplicate prerequisite");
                foreach (string id in node.prerequisites)
                {
                    var previous = nodes.FirstOrDefault(n => n.id == id);
                    if (previous == null) throw new ArgumentException("Missing prerequisite: " + id);
                    Visit(previous);
                }
                visiting.Remove(node.id);visited.Add(node.id);
                Cost(node, node.maxLevel - 1);
            }
            foreach (var node in nodes) Visit(node);
        }
    }

    public sealed class ProgressionService
    {
        readonly ProfileState profile;readonly ShopDatabase data;
        public ProgressionService(ProfileState profile, ShopDatabase data) { this.profile = profile;this.data = data; }
        public ActionResult CanBuy(string id)
        {
            var node = ProgressionRules.Nodes(data).FirstOrDefault(n => n.id == id);
            if (node == null) return ActionResult.No("unknown_node");
            int level = ProgressionRules.Level(profile, node, data);
            if (level >= node.maxLevel) return ActionResult.No("max_level");
            if (node.prerequisites.Any(p => ProgressionRules.Level(profile, ProgressionRules.Nodes(data).First(n => n.id == p), data) == 0))
                return ActionResult.No("prerequisite_required");
            return profile.points < ProgressionRules.Cost(node, level) ? ActionResult.No("insufficient_points") : ActionResult.Yes();
        }
        public ActionResult Buy(string id)
        {
            var check = CanBuy(id);if (!check.ok) return check;
            var node = ProgressionRules.Nodes(data).First(n => n.id == id);
            int level = ProgressionRules.Level(profile, node, data);
            profile.points -= ProgressionRules.Cost(node, level);
            if (profile.nodeRanks == null) profile.nodeRanks = new List<NodeRank>();
            var rank = profile.nodeRanks.FirstOrDefault(r => r.id == id);
            if (rank == null) { rank = new NodeRank { id = id };profile.nodeRanks.Add(rank); }
            rank.level = level + 1;
            if (!string.IsNullOrEmpty(node.relic) && !profile.ownedRelics.Contains(node.relic)) profile.ownedRelics.Add(node.relic);
            return ActionResult.Yes();
        }
        public ActionResult Toggle(string id)
        {
            var node = ProgressionRules.Nodes(data).FirstOrDefault(n => n.id == id);
            if (node == null || string.IsNullOrEmpty(node.relic) || ProgressionRules.Level(profile, node, data) < 1)
                return ActionResult.No("node_not_owned_or_not_equippable");
            if (profile.equippedRelics.Remove(node.relic)) return ActionResult.Yes();
            if (ProgressionRules.UsedCapacity(profile, data) + node.capacity > data.rules.equipLimit) return ActionResult.No("equip_capacity");
            profile.equippedRelics.Add(node.relic);return ActionResult.Yes();
        }
    }
}
