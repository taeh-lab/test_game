using System;
using System.Collections.Generic;
using UnityEngine;

namespace Merchant.Features.Trading
{
    [Serializable] public sealed class TradeStockEntry
    {
        public string instanceId;
        public TradeProductDefinition product;
    }
    [Serializable] public sealed class CustomerVisit
    {
        public CustomerDefinition customer;
        [Tooltip("Seller only. Must match one stock instanceId; each stock item can be offered once.")]
        public string offeredInstanceId;
    }
    [Serializable] public sealed class TradeVisitSpec
    {
        public string customerId, customerName, offeredInstanceId, acceptedDefinitionId;
        public VisitKind role;
    }

    [CreateAssetMenu(menuName = "Merchant/Trading/Scenario", fileName = "TradeScenario")]
    public sealed class TradeScenario : ScriptableObject
    {
        [Min(0)] public int startingGold = 100;
        public TradeStockEntry[] stock = Array.Empty<TradeStockEntry>();
        public CustomerVisit[] visits = Array.Empty<CustomerVisit>();

        public string ConfigurationError()
        {
            if (startingGold < 0) return "Starting Gold must be nonnegative.";
            if (stock == null || stock.Length == 0) return "Stock is empty.";
            if (visits == null || visits.Length == 0) return "Visits is empty.";
            var ids = new HashSet<string>(StringComparer.Ordinal);
            var definitions = new Dictionary<string, TradeProductDefinition>(StringComparer.Ordinal);
            foreach (var s in stock) {
                if (s == null || string.IsNullOrWhiteSpace(s.instanceId) || !ids.Add(s.instanceId)) return "Stock instanceId is missing or duplicated.";
                var p = s.product;
                if (!p || string.IsNullOrWhiteSpace(p.definitionId) || string.IsNullOrWhiteSpace(p.displayName) || !p.icon || p.purchasePrice < 0 || p.salePrice < 0)
                    return "Product requires ID, name, icon, and nonnegative prices.";
                if (definitions.TryGetValue(p.definitionId, out var other) && other != p) return "Different product assets share one definitionId.";
                definitions[p.definitionId] = p;
            }
            var offers = new HashSet<string>(StringComparer.Ordinal);
            foreach (var v in visits) {
                var c = v == null ? null : v.customer;
                if (!c || string.IsNullOrWhiteSpace(c.customerId) || string.IsNullOrWhiteSpace(c.displayName)) return "Visit requires a customer with ID and name.";
                if (c.role != VisitKind.Seller && c.role != VisitKind.Buyer) return "Customer role must be Seller or Buyer.";
                if (!c.visualPrefab || !c.visualPrefab.GetComponent<CustomerAppearance>()) return "Customer prefab requires CustomerAppearance on its root.";
                if (c.role == VisitKind.Seller && (string.IsNullOrWhiteSpace(v.offeredInstanceId) || !ids.Contains(v.offeredInstanceId) || !offers.Add(v.offeredInstanceId)))
                    return "Seller offer must match stock and may appear only once.";
                if (c.role == VisitKind.Buyer && !string.IsNullOrEmpty(v.offeredInstanceId)) return "Buyer offeredInstanceId must be empty.";
                if (c.role == VisitKind.Buyer && c.acceptedProduct && (!definitions.TryGetValue(c.acceptedProduct.definitionId, out var product) || product != c.acceptedProduct))
                    return "Buyer acceptedProduct must reference a product in stock, or be empty.";
            }
            return null;
        }
        public TradeSample[] CreateCatalog()
        {
            var error = ConfigurationError(); if (error != null) throw new ArgumentException(error);
            var result = new TradeSample[stock.Length];
            for (int i = 0; i < result.Length; i++) result[i] = new TradeSample { instanceId = stock[i].instanceId,
                definitionId = stock[i].product.definitionId, purchasePrice = stock[i].product.purchasePrice, salePrice = stock[i].product.salePrice };
            return result;
        }
        public TradeVisitSpec[] CreateVisits()
        {
            var error = ConfigurationError(); if (error != null) throw new ArgumentException(error);
            var result = new TradeVisitSpec[visits.Length];
            for (int i = 0; i < result.Length; i++) {
                var c = visits[i].customer;
                result[i] = new TradeVisitSpec { customerId = c.customerId, customerName = c.displayName, role = c.role,
                    offeredInstanceId = visits[i].offeredInstanceId,
                    acceptedDefinitionId = c.role == VisitKind.Buyer && c.acceptedProduct ? c.acceptedProduct.definitionId : null };
            }
            return result;
        }
    }
}
