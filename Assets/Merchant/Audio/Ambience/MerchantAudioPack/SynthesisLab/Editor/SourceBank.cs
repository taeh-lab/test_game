using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace Merchant.AudioSynthesisLab.Editor
{
    public static class SourceBank
    {
        public const int Rate=44100;
        public static readonly string[] Ids={"sine_440","triangle_220","square_110","saw_110","white_noise","pink_noise","brown_noise","impact","metal_ring","wood_friction","cloth_rustle","wood_knock"};
        public static float Duration(string id) { return id=="impact"?.12f:id=="wood_knock"?.18f:id=="metal_ring"?.9f:id=="wood_friction"?1.1f:id=="cloth_rustle"?1.2f:id.Contains("noise")?1.6f:.7f; }
        public static void Generate(string folder)
        {
            Directory.CreateDirectory(folder);
            for(int index=0;index<Ids.Length;index++) {
                string id=Ids[index],path=folder+"/"+id+".wav";if(File.Exists(path))continue;
                int count=(int)(Duration(id)*Rate);double[] values=new double[count];var rng=new System.Random(721+index);double fast=0,slow=0,brown=0,pink0=0,pink1=0,pink2=0,peak=0;
                for(int i=0;i<count;i++) {
                    double t=(double)i/Rate,noise=rng.NextDouble()*2-1,value=0;fast+=.38*(noise-fast);slow+=.028*(noise-slow);brown=Math.Max(-1,Math.Min(1,(brown+noise*.035)*.999));
                    pink0=.99765*pink0+noise*.099046;pink1=.963*pink1+noise*.2965164;pink2=.57*pink2+noise*1.0526913;
                    switch(id) {
                        case "sine_440":value=Math.Sin(2*Math.PI*440*t);break;
                        case "triangle_220":value=2/Math.PI*Math.Asin(Math.Sin(2*Math.PI*220*t));break;
                        case "square_110":value=Math.Sin(2*Math.PI*110*t)>=0?1:-1;break;
                        case "saw_110":value=2*(t*110-Math.Floor(t*110+.5));break;
                        case "white_noise":value=noise;break;
                        case "pink_noise":value=(pink0+pink1+pink2+noise*.1848)*.2;break;
                        case "brown_noise":value=brown;break;
                        case "impact":value=(noise*.65+Math.Sin(2*Math.PI*190*t)*.35)*Math.Exp(-t*75);break;
                        case "metal_ring":value=Math.Sin(2*Math.PI*2143*t)*Math.Exp(-t*8)+.58*Math.Sin(2*Math.PI*3571*t)*Math.Exp(-t*12)+.35*Math.Sin(2*Math.PI*5317*t)*Math.Exp(-t*18)+noise*.08*Math.Exp(-t*100);break;
                        case "wood_friction":value=(fast-slow)*(.5+.18*Math.Sin(t*2*Math.PI*13)+.16*Math.Sin(t*2*Math.PI*37))+.14*slow*Math.Sin(t*2*Math.PI*178);value*=.7+.3*Math.Sin(t*2*Math.PI*1.8);break;
                        case "cloth_rustle":value=(fast*.4+noise*.12)*(.35+.3*Math.Pow(Math.Sin(t*2*Math.PI*2.4),2));break;
                        case "wood_knock":value=(Math.Sin(2*Math.PI*158*t)+.5*Math.Sin(2*Math.PI*327*t)+.3*noise)*Math.Exp(-t*55);break;
                    }
                    double attack=id=="impact"||id=="metal_ring"||id=="wood_knock"?.001:.012;
                    double env=Math.Min(1,Math.Min(t/attack,((double)(count-1-i)/Rate)/.018));value*=Math.Max(0,env);values[i]=value;peak=Math.Max(peak,Math.Abs(value));
                }
                using(var f=new FileStream(path,FileMode.CreateNew))using(var b=new BinaryWriter(f)) {
                    b.Write(Encoding.ASCII.GetBytes("RIFF"));b.Write(36+count*2);b.Write(Encoding.ASCII.GetBytes("WAVEfmt "));b.Write(16);b.Write((short)1);b.Write((short)1);b.Write(Rate);b.Write(Rate*2);b.Write((short)2);b.Write((short)16);b.Write(Encoding.ASCII.GetBytes("data"));b.Write(count*2);
                    foreach(double sample in values)b.Write((short)(sample/Math.Max(.001,peak)*.55*32767));
                }
            }
        }
    }
}
