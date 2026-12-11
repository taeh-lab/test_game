using System;
using System.Collections.Generic;
using UnityEngine;
namespace MerchantFramework {
[Serializable] public class MerchantState {
 public int points, bestDays, gold; public string runId=""; public List<string> claimed=new List<string>(), owned=new List<string>(), equipped=new List<string>(), read=new List<string>(); public List<string> documents=new List<string>{"wanted","ledger","letter","","",""};
}
public static class MerchantRules {
 public static readonly string[] Ids={"lineage","appraiser","regular","monster","blackmarket","negotiator"};
 public static readonly int[] Prices={2,3,2,4,5,3}, Slots={2,2,1,2,3,2};
 public static int Reward(int days,int profit,int special,int discoveries,int best,int bonusPercent=0){if(days<=0)return 0; long raw=(long)days+Math.Max(0,profit)/1000+Math.Max(0,special)+Math.Max(0,discoveries)+(days>best?5:0);return (int)Math.Min(int.MaxValue,raw*(100L+Math.Max(0,bonusPercent))/100);}
 public static bool Claim(MerchantState s,string id,int days,int profit,int special,int discoveries){if(string.IsNullOrEmpty(id)||s.claimed.Contains(id))return false; s.points=(int)Math.Min(int.MaxValue,(long)s.points+Reward(days,profit,special,discoveries,s.bestDays));s.bestDays=Math.Max(s.bestDays,days);s.claimed.Add(id);return true;}
 public static int Used(MerchantState s){int n=0;foreach(var id in s.equipped){int i=Array.IndexOf(Ids,id);if(i>=0)n+=Slots[i];}return n;}
 public static bool Buy(MerchantState s,int i){if(i<0||i>=Ids.Length||s.owned.Contains(Ids[i])||s.points<Prices[i])return false;s.points-=Prices[i];s.owned.Add(Ids[i]);return true;}
 public static bool Toggle(MerchantState s,int i){if(i<0||i>=Ids.Length||!s.owned.Contains(Ids[i]))return false;if(s.equipped.Remove(Ids[i]))return true;if(Used(s)+Slots[i]>5)return false;s.equipped.Add(Ids[i]);return true;}
 public static void NewRun(MerchantState s){s.runId=Guid.NewGuid().ToString();s.gold=1000+(s.equipped.Contains("lineage")?200:0);}
}
public static class MerchantSave {
 static string PathName=>System.IO.Path.Combine(Application.persistentDataPath,"merchant_mcp_smoke_v1.json");
 public static MerchantState Load(){foreach(var p in new[]{PathName,PathName+".bak"})try{if(System.IO.File.Exists(p)){var s=JsonUtility.FromJson<MerchantState>(System.IO.File.ReadAllText(p));if(s!=null&&s.claimed!=null&&s.owned!=null&&s.equipped!=null&&s.documents!=null&&s.documents.Count==6&&s.read!=null)return s;}}catch(Exception e){Debug.LogWarning(e.Message);}return new MerchantState();}
 public static void Save(MerchantState s){var p=PathName;System.IO.File.WriteAllText(p+".tmp",JsonUtility.ToJson(s,true));if(System.IO.File.Exists(p))System.IO.File.Replace(p+".tmp",p,p+".bak");else System.IO.File.Move(p+".tmp",p);}
}
}
