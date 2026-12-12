using System;
using UnityEngine;

namespace StarterKit.Preferences
{
    // Each game supplies its own key prefix and audio sources. No global singleton.
    public sealed class PlayerOptions
    {
        readonly string prefix;
        public string Locale { get; private set; }
        public float Volume { get; private set; }
        public event Action Changed;
        public PlayerOptions(string scope,string defaultLocale)
        {
            if (string.IsNullOrWhiteSpace(scope)) throw new ArgumentException(nameof(scope));
            prefix=scope+".";
            Locale=PlayerPrefs.GetString(prefix+"language",defaultLocale);
            Volume=Mathf.Clamp01(PlayerPrefs.GetFloat(prefix+"volume",.5f));
        }
        public void Set(string locale,float volume)
        {
            if(string.IsNullOrWhiteSpace(locale)||float.IsNaN(volume)||float.IsInfinity(volume))
                throw new ArgumentException("Invalid options");
            Locale=locale; Volume=Mathf.Clamp01(volume);
            PlayerPrefs.SetString(prefix+"language",Locale);
            PlayerPrefs.SetFloat(prefix+"volume",Volume);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }
        public void SetFullscreen(bool value)
        {
            PlayerPrefs.SetInt(prefix+"fullscreen",value?1:0);
            PlayerPrefs.Save(); ApplyDisplay();
        }
        public void ApplyDisplay()
        {
            if(!Application.isEditor && PlayerPrefs.HasKey(prefix+"fullscreen"))
                Screen.fullScreen=PlayerPrefs.GetInt(prefix+"fullscreen")==1;
        }
    }

    public sealed class AudioChannels : IDisposable
    {
        readonly AudioSource music, effects;
        readonly PlayerOptions options;
        public AudioChannels(PlayerOptions options,AudioSource music,AudioSource effects)
        {
            if(!music||!effects||music==effects) throw new ArgumentException("Two independent sources required");
            this.options=options;this.music=music;this.effects=effects;
            options.Changed+=Apply;Apply();
        }
        void Apply(){music.volume=effects.volume=options.Volume;}
        public void Loop(AudioClip clip)
        {
            music.Stop();music.clip=clip;music.loop=true;
            if(clip)music.Play();
        }
        public void Play(AudioClip clip){if(clip)effects.PlayOneShot(clip);}
        public void Dispose(){options.Changed-=Apply;}
    }
}
