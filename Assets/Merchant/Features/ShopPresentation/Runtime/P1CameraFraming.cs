using UnityEngine;
namespace LastForge.P1
{
    [RequireComponent(typeof(Camera))]
    public sealed class P1CameraFraming : MonoBehaviour
    {
        public float designAspect = 16f / 9f;
        void OnEnable() { Apply(); }
        void Update() { Apply(); }
        public void Apply()
        {
            var camera = GetComponent<Camera>();
            var target = camera.targetTexture;
            float aspect = target ? (float)target.width / target.height : (float)Screen.width / Mathf.Max(1, Screen.height);
            if (aspect < designAspect) {
                float height = aspect / designAspect;
                camera.rect = new Rect(0, (1 - height) / 2, 1, height);
            } else {
                float width = designAspect / aspect;
                camera.rect = new Rect((1 - width) / 2, 0, width, 1);
            }
        }
    }
}
