using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Text;

namespace Merchant.Features.ShopFoundation.Domain
{
    public sealed class EvaluationContext
    {
        public string Action { get; }
        public string ToolId { get; }
        public string ProductId { get; }
        public int Day { get; }

        public EvaluationContext(string action = null, string toolId = null, string productId = null, int day = 1)
        {
            Action = action; ToolId = toolId; ProductId = productId; Day = day;
        }
    }

    public sealed class StatPolicy
    {
        public string Id { get; }
        public double Minimum { get; }
        public double Maximum { get; }
        public bool Integer { get; }
        public bool Clamp { get; }

        StatPolicy(string id, double min, double max, bool integer, bool clamp)
        { Id = id; Minimum = min; Maximum = max; Integer = integer; Clamp = clamp; }

        public static StatPolicy For(string id)
        {
            switch (id)
            {
                case "starting_gold": case "living_cost": case "owned_capacity":
                case "buy_price": case "sell_price":
                    return new StatPolicy(id, 0, int.MaxValue, true, false);
                case "tool_zoom": return new StatPolicy(id, 1, 4, false, true);
                case "probability": return new StatPolicy(id, 0, 1, false, true);
                default: throw new ArgumentException("Unknown stat: " + id);
            }
        }
    }

    public sealed class StatTerm
    {
        public string Id { get; }
        public string Source { get; }
        public string Operation { get; }
        public double Value { get; }
        public int Stacks { get; }
        public bool Applied { get; }
        public string Reason { get; }

        public StatTerm(string id, string source, string operation, double value, int stacks = 1,
            bool applied = true, string reason = "matched")
        {
            if (string.IsNullOrEmpty(id) || !new[] { "flat", "percent", "multiply" }.Contains(operation) ||
                !StatEvaluator.Finite(value) || stacks < 1 || stacks > 16 || (operation == "multiply" && value < 0))
                throw new ArgumentException("Invalid stat term");
            Id = id; Source = source; Operation = operation; Value = value;
            Stacks = stacks; Applied = applied; Reason = reason;
        }
    }

    public sealed class StatEvaluation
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
        public string DataHash { get; }
        public int EffectRevision { get; }
        public EvaluationContext Context { get; }
        public ReadOnlyCollection<StatTerm> Terms { get; }

        internal StatEvaluation(StatPolicy policy, double basis, double flat, double percent, double multiply,
            double raw, double value, bool clamped, EvaluationContext context, IEnumerable<StatTerm> terms,
            string dataHash, int effectRevision)
        {
            StatId = policy.Id; Basis = basis; Flat = flat; Percent = percent; Multiplier = multiply;
            Raw = raw; Value = value; Clamped = clamped; Rounded = policy.Integer && value != raw;
            Context = context; Terms = Array.AsReadOnly(terms.ToArray());
            DataHash = dataHash; EffectRevision = effectRevision;
        }

        public string Describe()
        {
            string N(double n) => n.ToString("0.########", CultureInfo.InvariantCulture);
            var text = new StringBuilder(StatId + " | base " + N(Basis));
            foreach (var term in Terms)
                text.Append("\n").Append(term.Applied ? "+ " : "- ").Append(term.Id).Append(" [")
                    .Append(term.Source).Append("] ").Append(term.Operation).Append(' ').Append(N(term.Value))
                    .Append(" x").Append(term.Stacks).Append(" : ").Append(term.Reason);
            text.Append("\n(").Append(N(Basis)).Append(" + ").Append(N(Flat)).Append(") x (1 + ")
                .Append(N(Percent)).Append("/100) x ").Append(N(Multiplier)).Append(" = ").Append(N(Raw))
                .Append("\nFinal ").Append(N(Value));
            if (Clamped) text.Append(" [range clamped]");
            if (Rounded) text.Append(" [rounded away from zero]");
            return text.ToString();
        }
    }

    // Pure evaluation: no state writes, random draws, Unity objects, or event dispatch.
    public static class StatEvaluator
    {
        public static bool Finite(double n) => !double.IsNaN(n) && !double.IsInfinity(n);

        public static StatEvaluation Evaluate(StatPolicy policy, double basis, IEnumerable<StatTerm> input,
            EvaluationContext context = null, string dataHash = null, int effectRevision = 0)
        {
            if (policy == null || !Finite(basis)) throw new ArgumentException("Invalid evaluation input");
            var terms = input.OrderBy(t => t.Id, StringComparer.Ordinal).ToArray();
            if (terms.Select(t => t.Id).Distinct(StringComparer.Ordinal).Count() != terms.Length)
                throw new ArgumentException("Duplicate contribution ID");
            double flat = 0, percent = 0, multiply = 1;
            foreach (var term in terms.Where(t => t.Applied))
            {
                if (term.Operation == "flat") flat += term.Value * term.Stacks;
                else if (term.Operation == "percent") percent += term.Value * term.Stacks;
                else for (int i = 0; i < term.Stacks; i++) multiply *= term.Value;
            }
            double raw = (basis + flat) * (1 + percent / 100) * multiply;
            if (!Finite(raw)) throw new InvalidOperationException("Non-finite result: " + policy.Id);
            bool outside = raw < policy.Minimum || raw > policy.Maximum;
            if (outside && !policy.Clamp) throw new InvalidOperationException("Modifier result outside range: " + policy.Id);
            double result = Math.Max(policy.Minimum, Math.Min(policy.Maximum, raw));
            if (policy.Integer) result = Math.Round(result, MidpointRounding.AwayFromZero);
            return new StatEvaluation(policy, basis, flat, percent, multiply, raw, result, outside,
                context, terms, dataHash, effectRevision);
        }
    }
}
