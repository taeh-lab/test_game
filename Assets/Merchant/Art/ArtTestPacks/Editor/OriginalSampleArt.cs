using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Merchant.ArtTestPacks.Editor
{
    // Original geometric placeholders. No third-party art or fonts are copied.
    public static class OriginalSampleArt
    {
        public static readonly string[] Names = {
            "tile", "disc", "halo", "key", "charm", "letter", "letter_back", "bottle", "bottle_back", "coin", "stone", "book", "map", "leaf", "gem", "seal", "lantern", "tool", "ring", "scroll",
            "body", "face_neutral", "face_happy", "face_angry", "face_surprise", "eyes_open", "eyes_closed", "mouth_closed", "mouth_open",
            "walker0", "walker1", "walker2", "walker3", "walker4", "walker5",
            "rain", "snow", "fog", "dust", "smoke", "fire", "splash", "streak", "city_day", "city_night", "city_evening"
        };
        public static void Generate(string folder)
        {
            foreach (string name in Names) {
                string path = folder + "/" + name + ".png"; if (File.Exists(path)) continue;
                int w = name.StartsWith("city") ? 512 : 128, h = name.StartsWith("city") ? 256 : 128;
                var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
                var pixels = new Color[w*h];
                for (int y=0;y<h;y++) for (int x=0;x<w;x++) pixels[y*w+x] = Pixel(name, (x+.5f)/w, (y+.5f)/h);
                tex.SetPixels(pixels); tex.Apply(); File.WriteAllBytes(path, tex.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(path);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path); importer.textureType = TextureImporterType.Sprite; importer.spritePixelsPerUnit = 100; importer.alphaIsTransparency = true; importer.mipmapEnabled = false; importer.filterMode = FilterMode.Bilinear; importer.SaveAndReimport();
            }
            MakeAudio(folder + "/rain_loop.wav", 0); MakeAudio(folder + "/wind_loop.wav", 1); MakeAudio(folder + "/fire_loop.wav", 2);
            MakeAudio(folder + "/pickup.wav", 3); MakeAudio(folder + "/confirm.wav", 4); MakeAudio(folder + "/reject.wav", 5);
        }
        static Color C(string hex) { ColorUtility.TryParseHtmlString("#"+hex, out var c); return c; }
        static bool Box(float x,float y,float a,float b,float c,float d) { return x>a && x<c && y>b && y<d; }
        static bool Circle(float x,float y,float a,float b,float r) { return (x-a)*(x-a)+(y-b)*(y-b)<r*r; }
        static Color Pixel(string n, float x, float y)
        {
            Color gold = C("D8AD68"), cream = C("E5D3AB"), dark = C("24363C"), ink = C("594837");
            float dx=x-.5f, dy=y-.5f, r=Mathf.Sqrt(dx*dx+dy*dy);
            if (n.StartsWith("city")) {
                Color sky=n=="city_day"?C("8FA7A7"):n=="city_night"?C("243847"):C("AA7F70");
                int col=(int)(x*12); float height=.28f+((col*7)%5)*.065f;
                if (y<.13f) return C("31464B");
                if (y<height) { if (Mathf.Repeat(x*48,1)>.35f && Mathf.Repeat(y*18,1)>.55f) return n=="city_day"?C("6D8C8F"):C("D6B778"); return Color.Lerp(C("3B5058"),C("52686B"),(col%3)*.3f); }
                return Color.Lerp(sky,cream,y*.15f);
            }
            if (n=="tile") return Color.white;
            if (n=="disc") return r<.48f ? Color.white : Color.clear;
            if (n=="halo" || n=="fog" || n=="smoke") { float a=Mathf.Clamp01(1-Mathf.Sqrt(dx*dx*3+dy*dy*3)); return new Color(1,1,1,a*a*.8f); }
            if (n=="rain" || n=="streak") return Mathf.Abs(dx)<.055f && y>.08f && y<.92f?new Color(1,1,1,Mathf.Sin(y*Mathf.PI)):Color.clear;
            if (n=="dust" || n=="snow") return r<.3f?Color.white:Color.clear;
            if (n=="fire") return Mathf.Abs(dx)<(.38f*(1-y)) && y>.08f ? Color.Lerp(gold,cream,1-y):Color.clear;
            if (n=="splash") return Mathf.Abs(dy+Mathf.Abs(dx)*.5f)<.045f && Mathf.Abs(dx)<.43f?Color.white:Color.clear;
            if (n.StartsWith("walker")) { int i=n[n.Length-1]-'0'; Color c=Color.Lerp(C("253A41"),C("667779"),i*.1f); if(Circle(x,y,.5f,.78f,.115f)||Box(x,y,.33f,.28f,.67f,.7f)||Box(x,y,.34f,.06f,.46f,.35f)||Box(x,y,.54f,.06f,.66f,.35f))return c; if(i==5&&Box(x,y,.25f,.86f,.75f,.91f))return gold; return Color.clear; }
            if(n=="body") { if (Mathf.Abs(dx)<.42f*(1-y*.45f)&&y<.8f&&y>.03f) return Math.Abs(dx)<.03f?gold:C("466264"); return Color.clear; }
            if(n.StartsWith("face")) { if((dx*dx/.15f)+(dy*dy/.23f)<1) return n=="face_angry"?C("C69079"):n=="face_happy"?C("E7BE96"):n=="face_surprise"?C("E8CEAD"):C("D8B391");return Color.clear; }
            if(n.StartsWith("eyes")) { bool a=n=="eyes_open"?(Circle(x,y,.3f,.5f,.065f)||Circle(x,y,.7f,.5f,.065f)):(Box(x,y,.2f,.46f,.4f,.5f)||Box(x,y,.6f,.46f,.8f,.5f));return a?dark:Color.clear; }
            if(n.StartsWith("mouth"))return (n=="mouth_open"?Circle(x,y,.5f,.5f,.18f):Box(x,y,.32f,.47f,.68f,.52f))?ink:Color.clear;
            if(n=="key" || n=="tool") { bool a=r<.23f&&r>.12f&&y>.45f; a|=Box(x,y,.46f,.1f,.55f,.52f)||Box(x,y,.52f,.12f,.75f,.21f)||Box(x,y,.52f,.26f,.68f,.34f); return a?gold:Color.clear; }
            if(n=="letter"||n=="letter_back"||n=="scroll"||n=="map") {
                if(!Box(x,y,.09f,.19f,.91f,.81f))return Color.clear;
                if(n=="letter_back")return Circle(x,y,.5f,.5f,.11f)?C("9D554E"):cream;
                if(n=="map")return Mathf.Abs(Mathf.Sin(x*16)+Mathf.Cos(y*14))<.14f?C("879A84"):cream;
                if(y>.6f&&y<.63f&&x>.2f&&x<.75f)return ink;
                if(y>.47f&&y<.49f&&x>.2f&&x<.81f)return ink;
                if(y>.34f&&y<.36f&&x>.2f&&x<.6f)return ink;
                return cream;
            }
            if(n=="bottle"||n=="bottle_back"||n=="lantern") { if(Box(x,y,.4f,.72f,.6f,.88f))return gold; if(Box(x,y,.26f,.12f,.74f,.72f))return n=="bottle_back"?C("496B67"):C("7AA6A0"); return Color.clear; }
            if(n=="book") { if(Box(x,y,.13f,.12f,.87f,.87f))return x<.22f?gold:C("665262");return Color.clear; }
            if(n=="leaf")return (dx+dy)*(dx+dy)*2+(dx-dy)*(dx-dy)*8<.5f?C("8AA58A"):Color.clear;
            if(n=="gem"||n=="charm")return Mathf.Abs(dx)+Mathf.Abs(dy)<.42f?(x>.5f?C("A9C8B0"):C("6C9890")):Color.clear;
            if(n=="stone")return dx*dx/.16f+dy*dy/.1f<1?C("8A9895"):Color.clear;
            if(n=="ring")return r<.37f&&r>.25f?gold:Color.clear;
            if(n=="seal")return r<.37f?C("9D554E"):Color.clear;
            if(n=="coin")return r<.38f?(r>.31f?cream:gold):Color.clear;
            return Color.clear;
        }
        static void MakeAudio(string path,int kind)
        {
            if(File.Exists(path))return;
            const int hz=22050; int count=kind<3?hz*4:hz/5; var random=new System.Random(601+kind); float smooth=0;
            using(var stream=File.Create(path))using(var b=new BinaryWriter(stream)) {
                b.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));b.Write(36+count*2);b.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));b.Write(16);b.Write((short)1);b.Write((short)1);b.Write(hz);b.Write(hz*2);b.Write((short)2);b.Write((short)16);b.Write(System.Text.Encoding.ASCII.GetBytes("data"));b.Write(count*2);
                for(int i=0;i<count;i++) { float t=(float)i/hz;float noise=(float)random.NextDouble()*2-1;smooth=Mathf.Lerp(smooth,noise,kind==1?.015f:.2f); float edge=Mathf.Min(1,Mathf.Min(i,count-1-i)/(hz*.03f));float value=kind<3?(kind==0?noise*.12f:kind==1?smooth*.4f:smooth*.2f):(Mathf.Sin(t*(kind==3?700:kind==4?1000:300)*Mathf.PI*2)*.18f*(1-(float)i/count));b.Write((short)(Mathf.Clamp(value*edge,-1,1)*short.MaxValue)); }
            }
            AssetDatabase.ImportAsset(path);
        }
    }
}
