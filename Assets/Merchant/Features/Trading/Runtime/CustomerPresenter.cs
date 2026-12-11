using UnityEngine;

namespace Merchant.Features.Trading
{
    public sealed class CustomerPresenter : MonoBehaviour
    {
        public Transform anchor;
        GameObject current;
        CustomerDefinition shown;
        public void Present(CustomerDefinition definition)
        {
            if (shown == definition && current) return;
            Hide();
            if (!definition) return;
            current = Instantiate(definition.visualPrefab, anchor ? anchor : transform, false);
            current.GetComponent<CustomerAppearance>().Apply(definition); current.SetActive(true); shown = definition;
        }
        public void Hide() { if (current) { current.SetActive(false); Destroy(current); } current = null; shown = null; }
        void OnDisable() { Hide(); }
    }
}
