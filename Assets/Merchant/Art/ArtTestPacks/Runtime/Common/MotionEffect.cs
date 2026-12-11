using UnityEngine;

namespace Merchant.ArtTestPacks
{
    public class MotionEffect : MonoBehaviour
    {
        public Vector3 positionAmplitude;
        public Vector3 scaleAmplitude = new Vector3(0, .012f, 0);
        public float angleAmplitude, frequency = .8f, phase;
        public bool reducedMotion;
        Vector3 origin, size; Quaternion rotation; bool captured;
        void OnEnable() { origin = transform.localPosition; size = transform.localScale; rotation = transform.localRotation; captured = true; }
        void Update()
        {
            float w = reducedMotion ? 0 : Mathf.Sin(Time.unscaledTime * frequency * Mathf.PI * 2 + phase);
            transform.localPosition = origin + positionAmplitude * w;
            transform.localScale = Vector3.Scale(size, Vector3.one + scaleAmplitude * w);
            transform.localRotation = rotation * Quaternion.Euler(0, 0, angleAmplitude * w);
        }
        void OnDisable() { if (!captured) return; transform.localPosition = origin; transform.localScale = size; transform.localRotation = rotation; }
    }
}
