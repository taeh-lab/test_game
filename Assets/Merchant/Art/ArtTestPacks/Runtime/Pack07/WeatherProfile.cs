using UnityEngine;

namespace Merchant.ArtTestPacks
{
    public enum WeatherStyle { Clear, Rain, Snow, Fog, Dust, Smoke, Fire }
    [CreateAssetMenu(menuName = "Merchant Art Tests/Weather Profile")]
    public class WeatherProfile : ScriptableObject
    {
        public WeatherStyle style;
        [Range(0, 1)] public float density = .5f;
        public float speed = 300, wind = -35;
        public Color tint = Color.white;
        public Color sky = new Color(.24f, .35f, .42f);
        public Color particle = new Color(.7f, .85f, 1, .5f);
        public bool lightning, windowStreaks;
        public AudioClip ambience;
        [Range(0, 1)] public float volume = .18f;
    }
}
