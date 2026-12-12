using System;
using System.Collections.Generic;
using System.Linq;

namespace StarterKit.Features.CommonTools.Randomness
{
    public interface IRandomBits { ulong NextUInt64(); }
    // Explicit deterministic xorshift32-v1 stream. Not cryptographic; never Unity's global random.
    public sealed class SeededRandomBits : IRandomBits
    {
        uint state;
        public uint State => state;
        public SeededRandomBits(uint seed) { if (seed == 0) throw new ArgumentOutOfRangeException(nameof(seed)); state = seed; }
        uint Next() { unchecked { uint x = state; x ^= x << 13; x ^= x >> 17; x ^= x << 5; return state = x; } }
        public ulong NextUInt64() => ((ulong)Next() << 32) | Next();
    }
    public readonly struct WeightedOption
    {
        public readonly string Id; public readonly long Weight;
        public WeightedOption(string id, long weight) { Id = id; Weight = weight; }
    }
    public readonly struct SelectionResult
    {
        public readonly bool Success; public readonly string Code;
        public readonly IReadOnlyList<string> Ids;
        SelectionResult(bool success, string code, string[] ids) { Success = success; Code = code; Ids = Array.AsReadOnly(ids); }
        public static SelectionResult No(string code) => new SelectionResult(false, code, Array.Empty<string>());
        public static SelectionResult Yes(string[] ids) => new SelectionResult(true, "ok", (string[])ids.Clone());
    }
    public static class WeightedSelection
    {
        // Integer weights; zero excludes an option. No gameplay rewards/state are mutated here.
        public static SelectionResult Draw(IEnumerable<WeightedOption> options, int count, bool replacement, IRandomBits random)
        {
            if (options == null || random == null || count < 0 || count > 10000) return SelectionResult.No("invalid_draw");
            try
            {
                var entries = options.Take(10001).ToArray();
                if (entries.Length > 10000 || entries.Any(x => string.IsNullOrWhiteSpace(x.Id) || x.Weight < 0) || entries.Select(x => x.Id).Distinct(StringComparer.Ordinal).Count() != entries.Length) return SelectionResult.No("invalid_options");
                long total = 0; foreach (var entry in entries) total = checked(total + entry.Weight);
                if (count == 0) return SelectionResult.Yes(Array.Empty<string>());
                if (total == 0) return SelectionResult.No("empty_weight");
                if (!replacement && count > entries.Count(x => x.Weight > 0)) return SelectionResult.No("not_enough_options");
                var weights = entries.Select(x => x.Weight).ToArray(); var output = new string[count];
                for (int draw = 0; draw < count; draw++)
                {
                    ulong bound = (ulong)total, threshold = unchecked(0UL - bound) % bound, bits = 0; bool found = false;
                    for (int retry = 0; retry < 128; retry++) { bits = random.NextUInt64(); if (bits >= threshold) { found = true; break; } }
                    if (!found) return SelectionResult.No("random_rejected");
                    ulong position = bits % bound;
                    for (int i = 0; i < entries.Length; i++)
                    {
                        if (position >= (ulong)weights[i]) { position -= (ulong)weights[i]; continue; }
                        output[draw] = entries[i].Id;
                        if (!replacement) { total -= weights[i]; weights[i] = 0; } break;
                    }
                }
                return SelectionResult.Yes(output);
            }
            catch (OverflowException) { return SelectionResult.No("weight_overflow"); }
            catch { return SelectionResult.No("random_error"); }
        }
    }
}
