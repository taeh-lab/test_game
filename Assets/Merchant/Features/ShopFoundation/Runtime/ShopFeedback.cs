using Merchant.Features.ShopFoundation.Domain;
using UnityEngine;
using UnityEngine.Events;

namespace Merchant.Features.ShopFoundation
{
    public sealed class ShopFeedback:MonoBehaviour
    {
        public ShopApplication source;public UnityEvent purchased=new UnityEvent(),sold=new UnityEvent(),appraised=new UnityEvent(),settled=new UnityEvent();ShopSession bound;
        void OnEnable(){if(source){source.SessionChanged+=Bind;Bind(source.Session);}}
        void OnDisable(){if(source)source.SessionChanged-=Bind;Bind(null);}
        void Bind(ShopSession session){if(bound!=null)bound.Signals.Published-=Receive;bound=session;if(bound!=null)bound.Signals.Published+=Receive;}
        void Receive(ShopSignal e){switch(e.name){case "trade.purchased":purchased.Invoke();break;case "trade.sold":sold.Invoke();break;case "item.appraised":appraised.Invoke();break;case "day.settled":settled.Invoke();break;}}
    }
}
