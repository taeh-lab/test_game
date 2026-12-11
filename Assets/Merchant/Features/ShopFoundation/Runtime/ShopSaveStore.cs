using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using Merchant.Features.ShopFoundation.Domain;
using UnityEngine;

namespace Merchant.Features.ShopFoundation
{
    // Persistence knows DTOs and files, never tools, buttons, or gameplay commands.
    public sealed class ShopSaveStore
    {
        [Serializable]sealed class Envelope { public int version=1;public string payload,sha256; }
        readonly string folder;public string Error { get; private set; }
        public string PathName=>Path.Combine(folder,"shop.json");public bool Exists=>File.Exists(PathName);public bool HasBackup=>File.Exists(PathName+".bak");
        public ShopSaveStore(string folder){this.folder=System.IO.Path.GetFullPath(folder);}
        public static string Hash(string s){using(var h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(Encoding.UTF8.GetBytes(s))).Replace("-","").ToLowerInvariant();}
        ShopDocument Read(string path)
        {
            if(new FileInfo(path).Length>4*1024*1024)throw new IOException("Save exceeds 4 MiB");
            var e=JsonUtility.FromJson<Envelope>(File.ReadAllText(path));if(e==null||e.version!=1||e.payload==null||e.sha256!=Hash(e.payload))throw new IOException("Save checksum/version mismatch");
            var d=JsonUtility.FromJson<ShopDocument>(e.payload);StateValidation.Validate(d);
            if(d.run!=null&&!string.IsNullOrEmpty(d.run.visitor.customer))throw new IOException("Unsafe active-customer checkpoint");return d;
        }
        public bool Load(out ShopDocument document)
        {
            try{if(!Exists&&HasBackup)throw new IOException("Main save missing; restore backup first");document=Exists?Read(PathName):new ShopDocument();Error=null;return true;}
            catch(Exception e){document=null;Error=e.Message;return false;}
        }
        public bool Save(ShopDocument live)
        {
            string temp=null;
            try{
                Directory.CreateDirectory(folder);
                using(var guard=new FileStream(PathName+".lock",FileMode.OpenOrCreate,FileAccess.Write,FileShare.None)){
                    if(!Load(out var previous))throw new IOException(Error);if(previous.revision!=live.revision)throw new IOException("Save changed in another session; reload it");
                    var candidate=JsonCopy.Copy(live);candidate.revision=checked(live.revision+1);StateValidation.Validate(candidate);
                    if(candidate.run!=null&&!string.IsNullOrEmpty(candidate.run.visitor.customer))throw new IOException("Finish the customer before saving");
                    string payload=JsonUtility.ToJson(candidate);byte[] bytes=Encoding.UTF8.GetBytes(JsonUtility.ToJson(new Envelope{payload=payload,sha256=Hash(payload)},true));
                    if(bytes.Length>4*1024*1024)throw new IOException("Save exceeds 4 MiB");
                    temp=System.IO.Path.Combine(folder,"shop."+Guid.NewGuid().ToString("N")+".tmp");
                    using(var stream=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){stream.Write(bytes,0,bytes.Length);stream.Flush(true);}
                    if(Exists)File.Replace(temp,PathName,PathName+".bak");else File.Move(temp,PathName);live.revision=candidate.revision;
                }Error=null;return true;
            }catch(Exception e){Error=e.Message;return false;}
            finally{if(temp!=null&&File.Exists(temp))try{File.Delete(temp);}catch(Exception){}}
        }
        public bool Recover()
        {
            string temp=null;
            try{
                using(var guard=new FileStream(PathName+".lock",FileMode.OpenOrCreate,FileAccess.Write,FileShare.None)){
                    Read(PathName+".bak");if(Exists)File.Copy(PathName,PathName+".preserved."+Guid.NewGuid().ToString("N"));
                    temp=System.IO.Path.Combine(folder,"recover."+Guid.NewGuid().ToString("N")+".tmp");File.Copy(PathName+".bak",temp);
                    if(Exists)File.Replace(temp,PathName,null);else File.Move(temp,PathName);
                }Error=null;return true;
            }catch(Exception e){Error=e.Message;return false;}
            finally{if(temp!=null&&File.Exists(temp))try{File.Delete(temp);}catch(Exception){}}
        }
    }
}
