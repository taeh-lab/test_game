using System;
using UnityEngine;
using UnityEngine.UI;

namespace Merchant.AudioSynthesisLab
{
    public class AudioLab : MonoBehaviour
    {
        public AudioCue[] cues;
        public AudioClip[] primitives;
        public AudioSource[] voices;
        public Text title, status, primitiveLabel, variantLabel, modeLabel;
        public Text[] layerLabels;
        public RectTransform levelBar, progressBar;
        public Slider volumeSlider;
        [Range(0, .6f)] public float volume = .22f;
        public bool muted;
        public int CueIndex { get; private set; }
        public int VariantIndex { get; private set; }
        public bool LayeredMode { get; private set; }
        public bool IsBusy { get; private set; }
        public bool[] layerEnabled = new bool[12];
        public float OutputRms { get; private set; }
        public int PlaysStarted { get; private set; }
        public double StartDsp { get; private set; }
        public double EndDsp { get; private set; }
        readonly float[] output = new float[512];
        int primitiveIndex;
        public AudioVariation Current => cues[CueIndex].variations[VariantIndex];
        void Awake() { ResetLayers(); ApplyVolume(volume); RefreshLabels(); }
        public void ResetLayers() { for(int i=0;i<layerEnabled.Length;i++)layerEnabled[i]=true; RefreshLabels(); }
        public void SetVolume(float value) { ApplyVolume(value); }
        void ApplyVolume(float value) { volume=Mathf.Clamp(value,0,.6f); for(int i=0;i<voices.Length;i++)if(voices[i]) {voices[i].volume=volume;voices[i].mute=muted||(LayeredMode&&!layerEnabled[i]);} }
        public void SetMuted(bool value) { muted=value;ApplyVolume(volume); }
        public void ToggleMute() { SetMuted(!muted); if(status)status.text=muted?"MUTED":"UNMUTED"; }
        public void SelectCoin() { Select(0); }
        public void SelectWood() { Select(1); }
        public void SelectDrawer() { Select(2); }
        public void SelectPouch() { Select(3); }
        public void Select(int index)
        {
            if(cues==null||index<0||index>=cues.Length)return;Stop();CueIndex=index;VariantIndex=0;ResetLayers();RefreshLabels();
        }
        public void NextVariant() { Stop();VariantIndex=(VariantIndex+1)%cues[CueIndex].variations.Length;ResetLayers();RefreshLabels(); }
        public void PlayBaked() { Play(false); }
        public void PlayLayers() { Play(true); }
        public void Play(bool layered)
        {
            Stop();LayeredMode=layered;ApplyVolume(volume);var variant=Current;StartDsp=AudioSettings.dspTime+.07;EndDsp=StartDsp;
            if(layered) {
                if(variant.layers.Length>voices.Length)throw new InvalidOperationException("Audio layer count exceeds the configured voice pool.");
                for(int i=0;i<variant.layers.Length;i++)if(layerEnabled[i]) { var layer=variant.layers[i];var v=voices[i];v.clip=layer.clip;v.PlayScheduled(StartDsp+layer.delay);EndDsp=Math.Max(EndDsp,StartDsp+layer.delay+layer.clip.length); }
            } else { voices[0].clip=variant.baked;voices[0].PlayScheduled(StartDsp);EndDsp=StartDsp+variant.baked.length; }
            IsBusy=EndDsp>StartDsp;PlaysStarted++;RefreshLabels();if(status)status.text=layered?"PLAYING / INDIVIDUAL LAYERS":"PLAYING / BAKED WAV";
        }
        public void Stop() { foreach(var v in voices)if(v) {v.Stop();v.clip=null;v.mute=muted;}IsBusy=false;OutputRms=0;if(status)status.text="STOPPED"; }
        public void ToggleLayer(int index) { if(index<0||index>=layerEnabled.Length)return;layerEnabled[index]=!layerEnabled[index];if(LayeredMode&&index<voices.Length)voices[index].mute=muted||!layerEnabled[index];RefreshLabels(); }
        public void NextPrimitive() { Stop();primitiveIndex=(primitiveIndex+1)%primitives.Length;RefreshLabels(); }
        public void PlayPrimitive()
        {
            Stop();LayeredMode=false;ApplyVolume(volume);voices[0].clip=primitives[primitiveIndex];StartDsp=AudioSettings.dspTime+.07;EndDsp=StartDsp+voices[0].clip.length;voices[0].PlayScheduled(StartDsp);IsBusy=true;if(status)status.text="SOURCE / "+primitives[primitiveIndex].name;
        }
        void Update()
        {
            AudioListener.GetOutputData(output,0);double sum=0;foreach(float sample in output)sum+=sample*sample;OutputRms=(float)Math.Sqrt(sum/output.Length);
            if(levelBar)levelBar.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,Mathf.Clamp01(OutputRms*18)*620);
            if(progressBar)progressBar.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,IsBusy?(float)Math.Max(0,Math.Min(1,(AudioSettings.dspTime-StartDsp)/Math.Max(.01,EndDsp-StartDsp)))*620:0);
            if(IsBusy&&AudioSettings.dspTime>EndDsp+.1){IsBusy=false;if(status)status.text="FINISHED";}
        }
        void RefreshLabels()
        {
            if(cues==null||cues.Length==0)return;
            if(title)title.text=cues[CueIndex].cueId.Replace('_',' ').ToUpperInvariant();
            if(variantLabel)variantLabel.text="VARIATION "+(VariantIndex+1)+" / "+cues[CueIndex].variations.Length;
            if(modeLabel)modeLabel.text=LayeredMode?"MODE / LAYERS":"MODE / BAKED";
            if(primitiveLabel&&primitives!=null&&primitives.Length>0)primitiveLabel.text=primitives[primitiveIndex].name;
            var layers=Current.layers;
            if(layerLabels!=null)for(int i=0;i<layerLabels.Length;i++)if(layerLabels[i])layerLabels[i].text=i<layers.Length?(layerEnabled[i]?"ON  ":"OFF ")+(i+1)+" / "+layers[i].sourceId+" / "+layers[i].delay.ToString("F2")+"s":"--";
        }
        void OnDisable() { Stop(); }
    }
}
