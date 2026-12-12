using System;

namespace StarterKit.Features.Purchasing.Storage
{
    public interface IPurchasePersistence
    {
        // Save the complete candidate, including balances, counts, stocks and request receipts.
        // Failure/exception MUST leave the previous checkpoint intact. No post-save gameplay callback here.
        PurchaseDecision Save(PurchaseSnapshot candidate);
    }
    // Standalone reference adapter. Real game wallets/DTOs must implement the same atomic store boundary.
    public sealed class MemoryPurchaseStore : IPurchaseStore
    {
        readonly object sync = new object();
        readonly IPurchasePersistence persistence;
        PurchaseSnapshot state;
        bool writing;
        public MemoryPurchaseStore(PurchaseSnapshot initial, IPurchasePersistence persistence = null)
        { state = initial ?? throw new ArgumentNullException(nameof(initial)); this.persistence = persistence; }
        public PurchaseSnapshot Read() { lock (sync) return state; }
        public PurchaseDecision TryCommit(long expectedVersion, PurchaseSnapshot candidate)
        {
            lock (sync)
            {
                if (writing) return PurchaseDecision.Deny("store_busy");
                if (state.Version != expectedVersion) return PurchaseDecision.Deny("stale_quote");
                if (candidate == null || candidate.Scope != state.Scope || expectedVersion == long.MaxValue || candidate.Version != expectedVersion + 1)
                    return PurchaseDecision.Deny("invalid_candidate");
                writing = true;
                try
                {
                    if (persistence != null) { var saved = persistence.Save(candidate); if (!saved.Allowed) return saved; }
                    state = candidate; return PurchaseDecision.Allow();
                }
                catch { return PurchaseDecision.Deny("save_failed"); }
                finally { writing = false; }
            }
        }
    }
}
