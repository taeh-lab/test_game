using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Rendering.Universal;
using Shop2D.M07_WeatherAtmosphere;
using Shop2D.M08_CharacterMotion;

namespace LastForge.P2
{
    public sealed class P2Atmosphere : MonoBehaviour
    {
        public WeatherRig weather;
        public WalkerMotion[] walkers;
        public Light2D globalLight, lanternLight;
        public SpriteRenderer sun, lantern;
        public SpriteRenderer[] townWindows;
        public AudioSource rainAudio, windAudio, marketAudio, nightAudio, fireAudio;
        public Button rainButton, snowButton, fogButton, nightButton, walkersButton, soundButton;
        public Text headline, detail, phase;
        public bool rain=true, snow=false, fog=false, night=true, showWalkers=true, sound=true;
        [Range(0,20)] public int population=6;
        Color[] windowDay;
        float nightBlend;
        bool bound;

        void OnEnable() {if(Application.isPlaying&&windowDay!=null&&!bound){Bind();ApplyWeather();ApplyPool();ApplySoundMute();RefreshLabels();}}

        void Start()
        {
            windowDay=new Color[townWindows.Length];
            for(int i=0;i<townWindows.Length;i++) windowDay[i]=townWindows[i].color;
            Bind(); ApplyWeather(); ApplyPool(); ApplySoundMute(); RefreshLabels();
        }
        void Bind()
        {
            rainButton.onClick.AddListener(ToggleRain); snowButton.onClick.AddListener(ToggleSnow);
            fogButton.onClick.AddListener(ToggleFog); nightButton.onClick.AddListener(ToggleNight);
            walkersButton.onClick.AddListener(ToggleWalkers); soundButton.onClick.AddListener(ToggleSound); bound=true;
        }
        void OnDisable()
        {
            if(bound) {
                rainButton.onClick.RemoveListener(ToggleRain); snowButton.onClick.RemoveListener(ToggleSnow);
                fogButton.onClick.RemoveListener(ToggleFog); nightButton.onClick.RemoveListener(ToggleNight);
                walkersButton.onClick.RemoveListener(ToggleWalkers); soundButton.onClick.RemoveListener(ToggleSound); bound=false;
            }
            foreach(var source in Sources()) if(source) source.Stop();
        }
        public void SetRain(bool value) {rain=value;ApplyWeather();RefreshLabels();}
        public void SetSnow(bool value) {snow=value;ApplyWeather();RefreshLabels();}
        public void SetFog(bool value) {fog=value;ApplyWeather();RefreshLabels();}
        public void SetNight(bool value) {night=value;if(weather)weather.SetNight(value);RefreshLabels();}
        public void SetWalkers(bool value) {showWalkers=value;ApplyPool();RefreshLabels();}
        public void SetPopulation(int value) {population=Mathf.Clamp(value,0,walkers.Length);ApplyPool();RefreshLabels();}
        public void SetSound(bool value) {sound=value;ApplySoundMute();RefreshLabels();}
        void ToggleRain(){SetRain(!rain);} void ToggleSnow(){SetSnow(!snow);} void ToggleFog(){SetFog(!fog);}
        void ToggleNight(){SetNight(!night);} void ToggleWalkers(){SetWalkers(!showWalkers);} void ToggleSound(){SetSound(!sound);}
        void ApplyWeather()
        {
            if(!weather)return;
            // Reuse the pack's mode selection, then permit independent combinations for review.
            weather.SetWeather(rain?1:snow?2:fog?3:0); weather.SetNight(night);
            Particle(weather.rain,rain);Particle(weather.snow,snow);Particle(weather.fog,fog);
        }
        static void Particle(ParticleSystem system,bool enabled)
        {
            if(!system)return;
            if(enabled) {if(!system.isPlaying)system.Play();}
            else system.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        }
        void ApplyPool() {if(walkers==null)return;for(int i=0;i<walkers.Length;i++)walkers[i].gameObject.SetActive(showWalkers&&i<population);}
        AudioSource[] Sources() {return new[]{rainAudio,windAudio,marketAudio,nightAudio,fireAudio};}
        void ApplySoundMute() {foreach(var source in Sources())if(source)source.mute=!sound;}
        static void Mix(AudioSource source,float target)
        {
            if(!source||!source.clip)return;
            source.volume=Mathf.MoveTowards(source.volume,target,Time.unscaledDeltaTime*.08f);
            if(target>0&&!source.isPlaying)source.Play();
            if(target==0&&source.volume<=.0001f&&source.isPlaying)source.Stop();
        }
        void Update()
        {
            nightBlend=Mathf.MoveTowards(nightBlend,night?1:0,Time.unscaledDeltaTime*.85f);
            if(globalLight){globalLight.intensity=Mathf.Lerp(1,.48f,nightBlend);globalLight.color=Color.Lerp(Color.white,new Color(.65f,.76f,1),nightBlend);}
            float flicker=1+.035f*Mathf.Sin(Time.unscaledTime*8.1f)+.02f*Mathf.Sin(Time.unscaledTime*13.7f);
            if(lanternLight)lanternLight.intensity=Mathf.Lerp(.3f,1.3f,nightBlend)*flicker;
            if(lantern)lantern.color=Color.Lerp(new Color(.87f,.79f,.54f),new Color(1,.8f,.38f),nightBlend);
            if(sun)sun.color=Color.Lerp(new Color(.85f,.82f,.65f),new Color(.77f,.85f,.91f),nightBlend);
            if(windowDay!=null)for(int i=0;i<townWindows.Length;i++)townWindows[i].color=Color.Lerp(windowDay[i],new Color(.96f,.77f,.39f),nightBlend);
            Mix(rainAudio,rain?.055f:0); Mix(windAudio,(snow||fog)?.022f:0);
            Mix(marketAudio,showWalkers&&!night?.025f:0); Mix(nightAudio,night?.02f:0); Mix(fireAudio,.018f);
        }
        static void Mark(Button button,bool active)
        {
            if(button&&button.targetGraphic)button.targetGraphic.color=active?new Color(1,.87f,.55f):new Color(.56f,.60f,.56f);
        }
        void RefreshLabels()
        {
            Mark(rainButton,rain);Mark(snowButton,snow);Mark(fogButton,fog);Mark(nightButton,night);Mark(walkersButton,showWalkers);Mark(soundButton,sound);
            if(headline)headline.text=(snow?"SNOW":rain?"RAIN":fog?"FOG":"CLEAR SKY")+(night?" / LANTERN NIGHT":" / DAYLIGHT");
            if(detail)detail.text=(showWalkers?population:0)+" passers-by   /   ambience "+(sound?"on":"muted")+"   /   layout preserved";
            if(phase)phase.text="02   /   ATMOSPHERE";
        }
    }
}
