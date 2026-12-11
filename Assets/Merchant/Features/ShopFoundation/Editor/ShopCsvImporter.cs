using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Merchant.Features.ShopFoundation.Domain;
using UnityEditor;
using UnityEngine;

namespace Merchant.Features.ShopFoundation.Editor
{
    public static class ShopCsvImporter
    {
        public const string Sheets="Assets/Merchant/Data/Shop/Sheets",Output="Assets/Merchant/Data/Shop/Generated/ShopCatalog.asset";
        [MenuItem("Tools/Merchant/Foundation/Import CSV")]
        public static void ImportMenu(){var c=Import();Selection.activeObject=c;Debug.Log("CSV import complete: "+c.database.products.Count+" products / "+c.database.modifiers.Count+" modifiers");}
        public static ShopCatalog Import()
        {
            var d=new ShopDatabase();var texts=new List<string>();
            Func<string, string[],List<Dictionary<string,string>>> rows=(name,headers)=>{
                string raw=File.ReadAllText(Path.Combine(Sheets,name+".csv"),Encoding.UTF8);texts.Add(name+"\n"+raw);
                var parsed=Parse(raw);if(parsed.Count<1||!parsed[0].SequenceEqual(headers))throw new InvalidDataException(name+".csv headers must be: "+string.Join(",",headers));
                var result=new List<Dictionary<string,string>>();foreach(var row in parsed.Skip(1)){
                    if(row.All(string.IsNullOrWhiteSpace))continue;if(row.Count!=headers.Length)throw new InvalidDataException(name+".csv row width mismatch");
                    result.Add(headers.Select((h,i)=>new{h,value=row[i]}).ToDictionary(x=>x.h,x=>x.value,StringComparer.Ordinal));
                }return result;
            };
            var r=rows("rules",new[]{"key","value"});if(r.Count!=11||r.Select(x=>x["key"]).Distinct().Count()!=r.Count)throw new InvalidDataException("Rules requires all 11 unique keys");
            foreach(var x in r){string v=x["value"];switch(x["key"]){
                case "starting_gold":d.rules.startingGold=Int(v);break;case "living_cost":d.rules.livingCost=Int(v);break;case "owned_capacity":d.rules.ownedCapacity=Int(v);break;
                case "slots":d.rules.slots=Int(v);break;case "equip_limit":d.rules.equipLimit=Int(v);break;case "points_per_day":d.rules.pointsPerDay=Int(v);break;
                case "minimum_reward":d.rules.minimumReward=Int(v);break;case "repeat_last_day":d.rules.repeatLastDay=Bool(v);break;case "identity_required":d.rules.identityRequired=Bool(v);break;
                case "appraisal_required":d.rules.appraisalRequired=Bool(v);break;case "default_difficulty":d.rules.defaultDifficulty=v;break;default:throw new InvalidDataException("Unknown rules key: "+x["key"]);
            }}
            d.products=rows("products",new[]{"id","name","icon","buy","sell","claimed","fake","finding"}).Select(x=>new ProductRow{id=x["id"],name=x["name"],icon=x["icon"],buy=Int(x["buy"]),sell=Int(x["sell"]),claimed=Int(x["claimed"]),fake=Bool(x["fake"]),finding=x["finding"]}).ToList();
            d.customers=rows("customers",new[]{"id","name","role","scar","feature","notice","product_filter"}).Select(x=>new CustomerRow{id=x["id"],name=x["name"],role=x["role"],scar=Bool(x["scar"]),feature=x["feature"],notice=x["notice"],productFilter=x["product_filter"]}).ToList();
            d.visits=rows("visits",new[]{"day","order","customer","product"}).Select(x=>new VisitRow{day=Int(x["day"]),order=Int(x["order"]),customer=x["customer"],product=x["product"]}).ToList();
            d.modifiers=rows("modifiers",new[]{"id","source","stat","operation","value"}).Select(x=>new ModifierRow{id=x["id"],source=x["source"],stat=x["stat"],operation=x["operation"],value=double.Parse(x["value"],NumberStyles.Float,CultureInfo.InvariantCulture)}).ToList();
            d.difficulties=rows("difficulties",new[]{"id","name"}).Select(x=>new DifficultyRow{id=x["id"],name=x["name"]}).ToList();
            d.relics=rows("relics",new[]{"id","name","cost"}).Select(x=>new RelicRow{id=x["id"],name=x["name"],cost=Int(x["cost"])}).ToList();
            d.tools=rows("tools",new[]{"id","name","action","zoom"}).Select(x=>new ToolRow{id=x["id"],name=x["name"],action=x["action"],zoom=double.Parse(x["zoom"],NumberStyles.Float,CultureInfo.InvariantCulture)}).ToList();
            if(File.Exists(Path.Combine(Sheets,"progression.csv")))d.progressionNodes=rows("progression",new[]{"id","name","description","relic","prerequisites","max_level","cost","capacity","x","y"}).Select(x=>new ProgressionNodeRow{
                id=x["id"],name=x["name"],description=x["description"],relic=x["relic"],prerequisites=string.IsNullOrEmpty(x["prerequisites"])?Array.Empty<string>():x["prerequisites"].Split('|'),
                maxLevel=Int(x["max_level"]),cost=Int(x["cost"]),capacity=Int(x["capacity"]),x=Int(x["x"]),y=Int(x["y"])}).ToList();
            if(File.Exists(Path.Combine(Sheets,"effects.csv")))d.effectRows=rows("effects",new[]{"id","source","stat","operation","value","tool","product","action","stacking","max_stacks","lifetime"}).Select(x=>new EffectRow{
                id=x["id"],source=x["source"],stat=x["stat"],operation=x["operation"],value=double.Parse(x["value"],NumberStyles.Float,CultureInfo.InvariantCulture),
                tool=x["tool"],product=x["product"],action=x["action"],stacking=x["stacking"],maxStacks=Int(x["max_stacks"]),lifetime=x["lifetime"]}).ToList();
            var cues=File.Exists(Path.Combine(Sheets,"feedback.csv"))?ShopCueImporter.Read(rows):null;
            var notices=rows("notice",new[]{"id","name","text","mark","scar"});if(notices.Count!=1)throw new InvalidDataException("Exactly one notice is supported in this foundation");
            var n=notices[0];d.notice=new NoticeRow{id=n["id"],name=n["name"],text=n["text"],mark=n["mark"],scar=Bool(n["scar"])};
            var relicVisuals=ShopRelicVisualImporter.Read(d,rows);
            d.sourceHash=ShopSaveStore.Hash(string.Join("\n",texts));d.Validate();
            var bindings=d.products.Select(p=>p.icon).Distinct(StringComparer.Ordinal).Select(path=>{
                if(!path.StartsWith("Assets/Merchant/Art/",StringComparison.Ordinal)||path.Contains(".."))throw new InvalidDataException("Icon path must remain in Merchant/Art");
                var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(path);if(!sprite)throw new InvalidDataException("Sprite missing: "+path);return new SpriteBinding{key=path,sprite=sprite};
            }).ToArray();
            foreach(var diff in d.difficulties){var numbers=new NumberRules(d,new[]{"difficulty."+diff.id});numbers.Value("starting_gold",d.rules.startingGold);numbers.Value("living_cost",d.rules.livingCost);foreach(var p in d.products){numbers.Value("buy_price",p.buy);numbers.Value("sell_price",p.sell);}}
            Folder("Assets/Merchant/Data/Shop/Generated");var asset=AssetDatabase.LoadAssetAtPath<ShopCatalog>(Output);
            if(!asset){asset=ScriptableObject.CreateInstance<ShopCatalog>();asset.database=d;asset.sprites=bindings;AssetDatabase.CreateAsset(asset,Output);}
            else{asset.database=d;asset.sprites=bindings;EditorUtility.SetDirty(asset);AssetDatabase.SaveAssetIfDirty(asset);}
            if(cues!=null)ShopCueImporter.Commit(cues,d.sourceHash);Merchant.Features.Progression.Editor.ProgressionAssets.Sync(d,relicVisuals);return asset;
        }
        public static void Folder(string path){if(AssetDatabase.IsValidFolder(path))return;var parent=Path.GetDirectoryName(path).Replace('\\','/');Folder(parent);if(string.IsNullOrEmpty(AssetDatabase.CreateFolder(parent,Path.GetFileName(path))))throw new IOException(path);}
        static int Int(string value)=>int.Parse(value,NumberStyles.Integer,CultureInfo.InvariantCulture);
        static bool Bool(string value)=>value=="1"||value.Equals("true",StringComparison.OrdinalIgnoreCase)?true:value=="0"||value.Equals("false",StringComparison.OrdinalIgnoreCase)?false:throw new InvalidDataException("Boolean must be true/false/1/0");
        static List<List<string>> Parse(string raw)
        {
            raw=raw.TrimStart('\uFEFF');var result=new List<List<string>>();var row=new List<string>();var cell=new StringBuilder();bool quoted=false;
            for(int i=0;i<raw.Length;i++){char c=raw[i];if(c=='"'){if(quoted&&i+1<raw.Length&&raw[i+1]=='"'){cell.Append('"');i++;}else quoted=!quoted;}
                else if(!quoted&&(c==','||c=='\n'||c=='\r')){row.Add(cell.ToString().Trim());cell.Clear();if(c!=','){result.Add(row);row=new List<string>();if(c=='\r'&&i+1<raw.Length&&raw[i+1]=='\n')i++;}}
                else cell.Append(c);
            }
            if(quoted)throw new InvalidDataException("Unclosed CSV quote");if(cell.Length>0||row.Count>0){row.Add(cell.ToString().Trim());result.Add(row);}return result;
        }
    }
    [CustomEditor(typeof(ShopCatalog))]public sealed class ShopCatalogInspector:UnityEditor.Editor
    {
        public override void OnInspectorGUI(){var c=(ShopCatalog)target;EditorGUILayout.HelpBox("Generated from CSV. Edit Data/Shop/Sheets, then Import CSV. Inspector is read-only.",MessageType.Info);EditorGUILayout.LabelField("Products / Modifiers",c.database.products.Count+" / "+c.database.modifiers.Count);if(GUILayout.Button("Import CSV"))ShopCsvImporter.ImportMenu();}
    }
}
