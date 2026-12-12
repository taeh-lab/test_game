using System;
using System.Collections.Generic;
using StarterKit.Features.Purchasing;
using StarterKit.Features.Purchasing.Storage;
using StarterKit.Sample;
using UnityEngine;

namespace StarterKit.Examples
{
    public sealed class PurchaseExample : ScriptableObject, IExamplePurchase
    {
        readonly PurchaseService service = new PurchaseService(
            new MemoryPurchaseStore(new PurchaseSnapshot("example",new Dictionary<string,long>{{"coin",12}})),
            new[]{new PurchaseOffer("token",new FixedPurchasePrice(new PurchaseCost("coin",3)))});
        public long Balance => service.State.Balance("coin");
        public string Buy()
        {
            var result=service.Quote("token",out var quote);
            return result.Allowed ? service.Buy(quote,Guid.NewGuid().ToString("N")).Code : result.Code;
        }
    }
}
