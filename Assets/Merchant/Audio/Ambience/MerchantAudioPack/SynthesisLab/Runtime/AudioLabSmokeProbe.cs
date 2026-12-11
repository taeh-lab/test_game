using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Merchant.AudioSynthesisLab
{
    public class AudioLabSmokeProbe : MonoBehaviour
    {
        [Serializable] public class CheckResult { public string name;public bool passed;public string detail; }
        [Serializable] public class Report
        {
            public string unityVersion;public bool finished;public int passed,failed;public List<CheckResult> checks=new List<CheckResult>();public List<string> errors=new List<string>();
        }
        public AudioLab lab;
        public bool Running { get; private set; }
        public Report report=new Report();
        readonly float[] output=new float[1024];
        Coroutine routine;
        bool backgroundBefore, restoreBackground;
        public string ReportJson() { return JsonUtility.ToJson(report,true); }
        void CaptureLog(string message,string trace,LogType type) { if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert)report.errors.Add(message); }
        [ContextMenu("Run Play Mode Smoke Checks")]
        public void Run()
        {
            if(Running)return;
            if(!Application.isPlaying)throw new InvalidOperationException("Run audio smoke checks in Play Mode.");
            report=new Report{unityVersion=Application.unityVersion};Running=true;backgroundBefore=Application.runInBackground;restoreBackground=true;Application.runInBackground=true;Application.logMessageReceived+=CaptureLog;routine=StartCoroutine(Checks());
        }
        void Check(string name,bool success,string detail) { report.checks.Add(new CheckResult{name=name,passed=success,detail=detail});if(success)report.passed++;else report.failed++; }
        static float Peak(AudioClip clip)
        {
            if(!clip)return 0;var samples=new float[clip.samples*clip.channels];if(!clip.GetData(samples,0))return 0;float peak=0;foreach(var v in samples)peak=Mathf.Max(peak,Mathf.Abs(v));return peak;
        }
        IEnumerator MeasureOutput(float seconds,Action<float> done)
        {
            float end=Time.realtimeSinceStartup+seconds,peak=0;
            while(Time.realtimeSinceStartup<end) { AudioListener.GetOutputData(output,0);foreach(float value in output)peak=Mathf.Max(peak,Mathf.Abs(value));yield return null; }
            done(peak);
        }
        IEnumerator Checks()
        {
            // This scene is isolated; no global volume, mixer or AudioListener settings are changed.
            lab.SetMuted(false);lab.SetVolume(.16f);lab.ResetLayers();
            foreach(var primitive in lab.primitives)Check("source/"+primitive.name,Peak(primitive)>.001f,"decoded PCM is non-silent");
            for(int c=0;c<lab.cues.Length;c++) {
                for(int v=0;v<lab.cues[c].variations.Length;v++) {var clip=lab.cues[c].variations[v].baked;float p=Peak(clip);bool lengthOk=Mathf.Abs(clip.length-lab.cues[c].seconds)<.00005f;Check("baked-data/"+clip.name,p>.001f&&p<.99f&&lengthOk,"peak="+p.ToString("F4")+", seconds="+clip.length.ToString("F4")+", expected="+lab.cues[c].seconds.ToString("F4"));}
                for(int mode=0;mode<2;mode++) {
                    lab.Select(c);lab.Play(mode==1);yield return new WaitForSecondsRealtime(.12f);
                    float measured=0;yield return MeasureOutput(.36f,p=>measured=p);
                    bool advanced=false;foreach(var voice in lab.voices)if(voice.isPlaying&&voice.timeSamples>0)advanced=true;
                    Check("play/"+lab.cues[c].cueId+"/"+(mode==1?"layers":"baked"),advanced&&measured>.00001f,"time advanced="+advanced+", output peak="+measured.ToString("F6"));
                    lab.Stop();yield return new WaitForSecondsRealtime(.12f);
                }
            }
            lab.Select(0);lab.NextVariant();Check("variation-selection",lab.VariantIndex==1,"second variation selected");
            lab.PlayLayers();lab.Stop();yield return new WaitForSecondsRealtime(.2f);bool stopped=true;foreach(var v in lab.voices)stopped&=!v.isPlaying;Check("cancel-scheduled-layers",stopped&&!lab.IsBusy,"all scheduled voices stopped");
            lab.Select(1);lab.SetMuted(true);lab.PlayBaked();yield return new WaitForSecondsRealtime(.16f);float silent=0;yield return MeasureOutput(.15f,p=>silent=p);Check("mute",silent<.00001f,"output peak="+silent.ToString("F7"));
            lab.SetMuted(false);float resumed=0;yield return MeasureOutput(.2f,p=>resumed=p);Check("unmute",resumed>.00001f,"output peak="+resumed.ToString("F6"));lab.Stop();yield return new WaitForSecondsRealtime(.12f);
            lab.Select(0);for(int i=0;i<lab.Current.layers.Length;i++)lab.ToggleLayer(i);lab.PlayLayers();yield return new WaitForSecondsRealtime(.16f);float disabled=0;yield return MeasureOutput(.2f,p=>disabled=p);Check("disable-all-layers",disabled<.00001f,"output peak="+disabled.ToString("F7"));lab.Stop();lab.ResetLayers();
            int voicesBefore=lab.voices.Length;lab.PlayBaked();lab.PlayLayers();yield return new WaitForSecondsRealtime(.15f);bool anyVoice=false;foreach(var voice in lab.voices)anyVoice|=voice.isPlaying;Check("rapid-replay-pool",lab.voices.Length==voicesBefore&&anyVoice,"fixed voice pool="+voicesBefore+", active voice="+anyVoice);lab.Stop();
            lab.NextPrimitive();lab.PlayPrimitive();yield return new WaitForSecondsRealtime(.16f);float primitiveOut=0;yield return MeasureOutput(.12f,p=>primitiveOut=p);Check("primitive-playback",primitiveOut>.00001f,"output peak="+primitiveOut.ToString("F6"));lab.Stop();
            Check("runtime-errors",report.errors.Count==0,"errors="+report.errors.Count);
            report.finished=true;Running=false;routine=null;Application.logMessageReceived-=CaptureLog;lab.SetVolume(.22f);if(lab.volumeSlider)lab.volumeSlider.SetValueWithoutNotify(.22f);lab.Select(0);RestoreBackground();
        }
        void RestoreBackground() { if(restoreBackground){Application.runInBackground=backgroundBefore;restoreBackground=false;} }
        void OnDisable() { if(routine!=null)StopCoroutine(routine);routine=null;Application.logMessageReceived-=CaptureLog;Running=false;if(lab)lab.Stop();RestoreBackground(); }
    }
}
