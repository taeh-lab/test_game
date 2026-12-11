using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace Merchant.AudioSynthesisLab.Editor
{
    [Serializable] public class LayerRecipe
    {
        public string source;
        public float delay, gain=1, pitch=1, highpass=50, lowpass=14000, duration;
    }
    [Serializable] public class SoundRecipe
    {
        public int version=1, seed=902, variants=2;
        public string id;
        public float seconds=1.6f, pitchVariation=.035f, timingVariation=.006f;
        public LayerRecipe[] layers;
    }
    public static class AudioRecipeBaker
    {
        public const string Root="Assets/Merchant/Audio/Ambience/MerchantAudioPack/SynthesisLab";
        public const string Generated=Root+"/Generated";
        public static readonly string[] CueIds={"coin_drop","wood_rub","drawer_open","coin_pouch"};
        public static string F(float n) { return n.ToString("0.######",CultureInfo.InvariantCulture); }
        static LayerRecipe L(string source,float delay,float gain,float pitch=1,float lowpass=14000,float highpass=50,float duration=0) { return new LayerRecipe{source=source,delay=delay,gain=gain,pitch=pitch,lowpass=lowpass,highpass=highpass,duration=duration}; }
        static SoundRecipe[] Defaults()
        {
            return new[] {
                new SoundRecipe{id="coin_drop",seconds=1.5f,layers=new[]{L("impact",0,.22f,1.6f,9000,700),L("metal_ring",0,.8f,1.2f,14000,600),L("impact",.32f,.13f,1.7f,9000,700),L("metal_ring",.32f,.55f,1.4f,14000,600),L("metal_ring",.54f,.32f,1.6f,14000,600),L("metal_ring",.70f,.18f,1.8f,14000,600)}},
                new SoundRecipe{id="wood_rub",seed=903,seconds=1.5f,layers=new[]{L("wood_friction",.02f,1,.9f,4200,140),L("brown_noise",.02f,.16f,1,700,65,1.15f),L("wood_knock",0,.14f,.8f,2000,80)}},
                new SoundRecipe{id="drawer_open",seed=904,seconds=1.8f,layers=new[]{L("wood_knock",0,.48f,.8f,2600,70),L("wood_friction",.08f,.88f,.85f,3600,120),L("triangle_220",.2f,.07f,1.3f,2000,120,.5f),L("wood_knock",1.36f,.6f,.75f,2400,70)}},
                new SoundRecipe{id="coin_pouch",seed=905,seconds=1.8f,layers=new[]{L("cloth_rustle",0,.9f,.92f,6000,170),L("metal_ring",.08f,.38f,1.5f,12000,800),L("metal_ring",.20f,.28f,1.8f,13000,800),L("metal_ring",.39f,.27f,1.2f,14000,800),L("metal_ring",.51f,.22f,1.6f,13000,800),L("metal_ring",.67f,.20f,1.9f,14000,800),L("cloth_rustle",.82f,.65f,1.2f,6200,170,.7f)}}
            };
        }
        public static void EnsureRecipes()
        {
            Directory.CreateDirectory(Root+"/Recipes");
            foreach(var recipe in Defaults()) { string path=Root+"/Recipes/"+recipe.id+".json";if(!File.Exists(path))using(var writer=new StreamWriter(new FileStream(path,FileMode.CreateNew),new UTF8Encoding(false)))writer.Write(JsonUtility.ToJson(recipe,true)); }
        }
        public static string LocateFFmpeg()
        {
            foreach(string folder in (Environment.GetEnvironmentVariable("PATH")??"").Split(Path.PathSeparator)) { try{string p=Path.Combine(folder.Trim('"'),"ffmpeg.exe");if(File.Exists(p))return p;}catch(ArgumentException){} }
            string link=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Microsoft/WinGet/Links/ffmpeg.exe");
            if(File.Exists(link))return link;
            throw new FileNotFoundException("FFmpeg not found. Call Bake with an explicit existing ffmpeg executable path. No install is performed.");
        }
        [MenuItem("Tools/Merchant/Audio Synthesis Lab/1 - Bake New Audio")]
        public static void BakeMenu() { Bake(LocateFFmpeg()); }
        public static void Bake(string ffmpegPath)
        {
            BakeAt(ffmpegPath,Generated);
        }
        public static void BakeRevision(string ffmpegPath,string revision)
        {
            if(!Regex.IsMatch(revision??"","^[A-Za-z0-9_-]+$"))throw new ArgumentException("Use letters, digits, underscore or dash for a revision.");
            string target=Root+"/RenderedVersions/"+revision;if(Directory.Exists(target))throw new IOException("Revision already exists; use a new revision name.");BakeAt(ffmpegPath,target);
        }
        static void BakeAt(string ffmpegPath,string outputRoot)
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stop Play Mode first.");
            if(!File.Exists(ffmpegPath))throw new FileNotFoundException("FFmpeg executable not found",ffmpegPath);
            Directory.CreateDirectory(outputRoot+"/Primitives");Directory.CreateDirectory(outputRoot+"/Layers");Directory.CreateDirectory(outputRoot+"/Effects");Directory.CreateDirectory(outputRoot+"/Cues");
            EnsureRecipes();SourceBank.Generate(outputRoot+"/Primitives");
            foreach(string id in CueIds) {
                var recipe=JsonUtility.FromJson<SoundRecipe>(File.ReadAllText(Root+"/Recipes/"+id+".json"));Validate(recipe,id);
                var cuePath=outputRoot+"/Cues/"+id+".asset";if(File.Exists(cuePath))continue;
                var cue=ScriptableObject.CreateInstance<AudioCue>();cue.cueId=id;cue.seconds=recipe.seconds;cue.variations=new AudioVariation[recipe.variants];
                for(int v=0;v<recipe.variants;v++) {
                    var random=new System.Random(recipe.seed+v*101);var variation=new AudioVariation{label="v"+(v+1).ToString("00"),layers=new AudioLayer[recipe.layers.Length]};cue.variations[v]=variation;
                    var layerPaths=new List<string>();var delays=new List<float>();
                    for(int i=0;i<recipe.layers.Length;i++) {
                        var l=recipe.layers[i];float pitch=l.pitch*(1+((float)random.NextDouble()*2-1)*recipe.pitchVariation);
                        float delay=Mathf.Max(0,l.delay+((float)random.NextDouble()*2-1)*recipe.timingVariation);float gain=l.gain*(.97f+(float)random.NextDouble()*.06f);
                        string source=outputRoot+"/Primitives/"+l.source+".wav",path=outputRoot+"/Layers/"+id+"_"+variation.label+"_"+i.ToString("00")+".wav";
                        float sourceDuration=l.duration>0?Mathf.Min(l.duration,SourceBank.Duration(l.source)):SourceBank.Duration(l.source);float renderedDuration=sourceDuration/pitch;
                        string filter="atrim=duration="+F(sourceDuration)+",asetpts=PTS-STARTPTS,asetrate="+F(SourceBank.Rate*pitch)+",aresample=44100,highpass=f="+F(l.highpass)+",lowpass=f="+F(l.lowpass)+",afade=t=in:d=0.002,afade=t=out:st="+F(Mathf.Max(0,renderedDuration-.025f))+":d=0.025,volume="+F(gain*.8f);
                        if(!File.Exists(path))Run(ffmpegPath,new[]{"-hide_banner","-loglevel","error","-nostdin","-n","-i",Path.GetFullPath(source),"-af",filter,"-ar","44100","-ac","1","-c:a","pcm_s16le",Path.GetFullPath(path)});
                        layerPaths.Add(path);delays.Add(delay);
                    }
                    string output=outputRoot+"/Effects/"+id+"_"+variation.label+".wav";
                    if(!File.Exists(output)) {
                        var args=new List<string>{"-hide_banner","-loglevel","error","-nostdin","-n"};foreach(string p in layerPaths){args.Add("-i");args.Add(Path.GetFullPath(p));}
                        var filter=new StringBuilder();var inputs=new StringBuilder();
                        for(int i=0;i<layerPaths.Count;i++){filter.Append('[').Append(i).Append(":a]adelay=").Append((int)Math.Round(delays[i]*1000)).Append(":all=1[l").Append(i).Append("]; ");inputs.Append("[l").Append(i).Append(']');}
                        filter.Append(inputs).Append("amix=inputs=").Append(layerPaths.Count).Append(":normalize=0:duration=longest:dropout_transition=0[out]");
                        // A separate final pass avoids FFmpeg 9 multi-input EOF shortening padded output.
                        string intermediate=Path.Combine(Path.GetTempPath(),"MerchantAudioMix-"+Guid.NewGuid().ToString("N")+".wav");
                        args.AddRange(new[]{"-filter_complex",filter.ToString(),"-map","[out]","-ar","44100","-ac","1","-c:a","pcm_s16le",intermediate});Run(ffmpegPath,args);
                        string finish="apad=whole_dur="+F(recipe.seconds)+",atrim=duration="+F(recipe.seconds)+",alimiter=limit=0.85:level=0:latency=1";
                        Run(ffmpegPath,new[]{"-hide_banner","-loglevel","error","-nostdin","-n","-i",intermediate,"-af",finish,"-ar","44100","-ac","1","-c:a","pcm_s16le",Path.GetFullPath(output)});
                    }
                    for(int i=0;i<layerPaths.Count;i++)variation.layers[i]=new AudioLayer{sourceId=recipe.layers[i].source,delay=(float)Math.Round(delays[i]*1000)/1000};
                }
                AssetDatabase.Refresh();
                for(int v=0;v<cue.variations.Length;v++) {
                    var variation=cue.variations[v];variation.baked=ImportPcm(outputRoot+"/Effects/"+id+"_"+variation.label+".wav");
                    for(int i=0;i<variation.layers.Length;i++)variation.layers[i].clip=ImportPcm(outputRoot+"/Layers/"+id+"_"+variation.label+"_"+i.ToString("00")+".wav");
                }
                AssetDatabase.CreateAsset(cue,cuePath);
            }
            AssetDatabase.Refresh();foreach(string id in SourceBank.Ids)ImportPcm(outputRoot+"/Primitives/"+id+".wav");
        }
        static void Validate(SoundRecipe r,string id)
        {
            if(r==null||r.version!=1||r.id!=id||!Regex.IsMatch(id,"^[a-z_]+$")||r.layers==null||r.layers.Length<1||r.layers.Length>12||r.variants<1||r.variants>8||r.seconds<=0||r.seconds>15)throw new InvalidDataException("Invalid recipe "+id);
            if(r.pitchVariation<0||r.pitchVariation>.2f||r.timingVariation<0||r.timingVariation>.1f)throw new InvalidDataException("Variation range invalid");
            foreach(var l in r.layers)if(Array.IndexOf(SourceBank.Ids,l.source)<0||l.pitch<.3f||l.pitch>3||l.delay<0||l.gain<0||l.gain>2||l.highpass<10||l.lowpass>18000||l.lowpass<=l.highpass||l.duration<0)throw new InvalidDataException("Invalid layer in "+id);
        }
        public static AudioClip ImportPcm(string path)
        {
            AssetDatabase.ImportAsset(path);var importer=(AudioImporter)AssetImporter.GetAtPath(path);var settings=importer.defaultSampleSettings;settings.loadType=AudioClipLoadType.DecompressOnLoad;settings.compressionFormat=AudioCompressionFormat.PCM;settings.sampleRateSetting=AudioSampleRateSetting.PreserveSampleRate;settings.preloadAudioData=true;importer.defaultSampleSettings=settings;importer.forceToMono=true;importer.SaveAndReimport();return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }
        static string Quote(string text)
        {
            // Windows argv quoting, no shell expansion (UseShellExecute=false).
            var b=new StringBuilder("\"");int slashes=0;foreach(char c in text){if(c=='\\'){slashes++;continue;}if(c=='\"'){b.Append('\\',slashes*2+1).Append(c);slashes=0;continue;}b.Append('\\',slashes).Append(c);slashes=0;}return b.Append('\\',slashes*2).Append('"').ToString();
        }
        static void Run(string executable,IEnumerable<string> args)
        {
            var quoted=new List<string>();foreach(string arg in args)quoted.Add(Quote(arg));
            var start=new ProcessStartInfo(executable,string.Join(" ",quoted)){UseShellExecute=false,CreateNoWindow=true,RedirectStandardError=true};
            using(var p=new Process{StartInfo=start}) {
                var errors=new StringBuilder();p.ErrorDataReceived+=(s,e)=>{if(e.Data!=null)lock(errors)errors.AppendLine(e.Data);};p.Start();p.BeginErrorReadLine();
                if(!p.WaitForExit(20000)){p.Kill();throw new TimeoutException("FFmpeg render timed out");}p.WaitForExit();if(p.ExitCode!=0)throw new InvalidOperationException("FFmpeg failed: "+errors);
            }
        }
    }
}
