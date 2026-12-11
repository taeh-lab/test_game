using System.Collections.Generic;
using System.Linq;
using Merchant.Features.ShopFoundation.Domain;
using UnityEngine;
using UnityEngine.UI;

namespace Merchant.Features.ShopFoundation
{
    public sealed class CustomerObject:MonoBehaviour
    {
        public GameObject body,scar;
        public void Show(CustomerRow customer){body.SetActive(customer!=null);if(customer!=null)scar.SetActive(customer.scar);}
    }
}
