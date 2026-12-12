using System;
using System.Collections.Generic;
using System.Linq;

namespace StarterKit.Features.Effects
{
    public enum StatOperation { Flat, Percent, Multiply }
    public enum StatRounding { None, NearestAwayFromZero, Floor, Ceiling }
    public enum StatRange { Reject, Clamp }
    public sealed class StatPolicy
    {
        public string Id { get; }
        public double Minimum { get; }
        public double Maximum { get; }
        public StatRounding Rounding { get; }
        public StatRange Range { get; }
        public StatPolicy(string id, double minimum, double maximum, StatRounding rounding = StatRounding.None, StatRange range = StatRange.Clamp)
        {
            if (string.IsNullOrWhiteSpace(id) || !StatCalculator.Finite(minimum) || !StatCalculator.Finite(maximum) || minimum > maximum ||
                !Enum.IsDefined(typeof(StatRounding), rounding) || !Enum.IsDefined(typeof(StatRange), range) ||
                (rounding != StatRounding.None && (minimum != Math.Truncate(minimum) || maximum != Math.Truncate(maximum))))
                throw new ArgumentException("Invalid stat policy or non-integral rounded bounds.");
            Id = id; Minimum = minimum; Maximum = maximum; Rounding = rounding; Range = range;
        }
    }
    public sealed class StatContribution
    {
        public string Id { get; }
        public string Source { get; }
        public StatOperation Operation { get; }
        public double Amount { get; }
        public int Stacks { get; }
        public bool Applied { get; }
        public string Reason { get; }
        public StatContribution(string id, string source, StatOperation operation, double amount, int stacks = 1, bool applied = true, string reason = "matched")
        {
            if (string.IsNullOrWhiteSpace(id) || !Enum.IsDefined(typeof(StatOperation), operation) || !StatCalculator.Finite(amount) || stacks < 1 || stacks > 1024 ||
                (operation == StatOperation.Multiply && amount < 0)) throw new ArgumentException("Invalid contribution.");
            Id = id; Source = source; Operation = operation; Amount = amount; Stacks = stacks; Applied = applied; Reason = reason;
        }
    }
    public sealed class StatResult
    {
        public string StatId { get; }
        public double Basis { get; }
        public double Flat { get; }
        public double Percent { get; }
        public double Multiplier { get; }
        public double Raw { get; }
        public double Value { get; }
        public bool Clamped { get; }
        public bool Rounded { get; }
        public IReadOnlyList<StatContribution> Terms { get; }
        internal StatResult(StatPolicy policy, double basis, double flat, double percent, double multiplier, double raw, double value, bool clamped, bool rounded, StatContribution[] terms)
        { StatId = policy.Id; Basis = basis; Flat = flat; Percent = percent; Multiplier = multiplier; Raw = raw; Value = value; Clamped = clamped; Rounded = rounded; Terms = Array.AsReadOnly((StatContribution[])terms.Clone()); }
    }
    // Formula/order follows the existing project's evaluator; no legacy DTO, stat IDs or mutable state.
    public static class StatCalculator
    {
        public static bool Finite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);
        public static StatResult Evaluate(StatPolicy policy, double basis, IEnumerable<StatContribution> input)
        {
            if (policy == null || !Finite(basis) || input == null) throw new ArgumentException("Invalid evaluation input.");
            var terms = input.ToArray();
            if (terms.Any(t => t == null) || terms.Select(t => t.Id).Distinct(StringComparer.Ordinal).Count() != terms.Length) throw new ArgumentException("Null/duplicate contribution.");
            terms = terms.OrderBy(t => t.Id, StringComparer.Ordinal).ToArray();
            double flat = 0, percent = 0, multiply = 1;
            foreach (var term in terms.Where(t => t.Applied))
            {
                switch (term.Operation)
                {
                    case StatOperation.Flat: flat += term.Amount * term.Stacks; break;
                    case StatOperation.Percent: percent += term.Amount * term.Stacks; break;
                    case StatOperation.Multiply: for (int i = 0; i < term.Stacks; i++) multiply *= term.Amount; break;
                }
                if (!Finite(flat) || !Finite(percent) || !Finite(multiply)) throw new OverflowException("Non-finite aggregate.");
            }
            double raw = (basis + flat) * (1 + percent / 100) * multiply;
            if (!Finite(raw)) throw new OverflowException("Non-finite stat result.");
            bool outside = raw < policy.Minimum || raw > policy.Maximum;
            if (outside && policy.Range == StatRange.Reject) throw new InvalidOperationException("Stat outside policy range.");
            double value = Math.Max(policy.Minimum, Math.Min(policy.Maximum, raw)), beforeRound = value;
            switch (policy.Rounding)
            {
                case StatRounding.NearestAwayFromZero: value = Math.Round(value, MidpointRounding.AwayFromZero); break;
                case StatRounding.Floor: value = Math.Floor(value); break;
                case StatRounding.Ceiling: value = Math.Ceiling(value); break;
            }
            return new StatResult(policy, basis, flat, percent, multiply, raw, value, outside, value != beforeRound, terms);
        }
    }
}
