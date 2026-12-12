using System;
using System.IO;
using System.Linq;
using StarterKit.Data;
using StarterKit.Features.Inventory.Placement;

namespace StarterKit.Sample
{
    public static class StarterChecks
    {
        public static int Run(string csv,string labels)
        {
            int count=0;
            void Check(bool condition,string label)
            {
                if(!condition) throw new Exception(label);
                count++;
            }
            var data=new Catalog(csv,labels);
            Check(data.Text("item.jade","ko")!="Jade","translation");
            Check(data.Text("item.jade","unknown")=="Jade","fallback");
            var added=new Catalog(csv.TrimEnd()+"\ntest,item.jade,jade,1,1",labels);
            Check(added.Has("test"),"extra row");
            try {new Catalog(csv.TrimEnd()+"\njade,item.jade,jade,1,1",labels);throw new Exception("duplicate");}
            catch(FormatException){count++;}
            var clock=new LogicalClock{Paused=true};
            Check(clock.Step(1)==0,"pause");
            var dir=Path.Combine(Path.GetTempPath(),"StarterKit-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try
            {
                var a=new DemoSession(data,dir);
                var state=a.State;
                Check(state.Collect(data,"jade",true)=="ok","claim");
                Check(state.Collect(data,"jade",true)=="claimed","duplicate");
                state.Collect(data,"jade"); state.Collect(data,"amber");
                var ids=state.Bag.Placements.Select(v=>v.Key).ToArray();
                Check(ids.Distinct().Count()==3,"unique");
                Check(state.Remove(ids[2])=="ok","remove");
                Check(state.Bag.Move(ids[0],4,2)==InventoryResult.Ok,"move");
                state.Effects.Register("boost","demo","player"); state.Effects.Advance(2);
                Check(state.Speed==2,"boost value");
                Check(a.Files.Save().Success,"first save");
                var b=new DemoSession(data,dir);
                Check(b.Files.Load().Success,"load");
                Check(b.State.Bag.TryGet(ids[0],out var slot)&&slot.X==4&&slot.Y==2,"position");
                Check(b.State.Items.Find(ids[1],out var item)&&item.OwnerId=="player" && item.DefinitionId=="jade","identity");
                Check(b.State.Items.IssuedIds().Contains(ids[2])&&!b.State.Items.Find(ids[2],out _),"removed id");
                Check(b.State.Claimed && b.State.Remaining==3,"timer and claim");
                b.State.Effects.Advance(3);
                Check(b.State.Remaining==0 && b.State.Speed==1,"expiry");
                Check(b.Files.Save().Success,"second save");
                Check(!a.Files.Save().Success,"stale writer");
                var live=b.State;
                File.WriteAllBytes(Path.Combine(dir,"checkpoint.sav"),new byte[]{1,2,3});
                Check(!b.Files.Load().Success && ReferenceEquals(live,b.State),"damaged file");
                Check(b.Files.Recover().Success && b.Files.Load().Success && b.State.Remaining==3,"backup");
                var full=new Expedition(data);
                for(int i=0;i<15;i++) full.Collect(data,"jade");
                Check(full.Collect(data,"jade",true)=="bag_full"&&!full.Claimed&&full.Items.Capture().Count==15,"atomic rejection");
                full.Remove(full.Bag.Placements[0].Key);
                Check(full.Collect(data,"jade",true)=="ok","retry");
                var codec=new Expedition.Codec(data);
                var broken=codec.Encode(full);
                broken[1]=0;
                try {codec.Decode(broken); throw new Exception("invalid catalog");}
                catch(InvalidDataException){count++;}
                return count;
            }
            finally {Directory.Delete(dir,true);}
        }
    }
}
