using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using StarterKit.Data;
using StarterKit.Features.CommonTools.Instances;
using StarterKit.Features.Effects;
using StarterKit.Features.Effects.Storage;
using StarterKit.Features.Inventory.Placement;
using StarterKit.Features.Saving;
using StarterKit.Features.Saving.Files;

namespace StarterKit.Sample
{
    public sealed class Expedition
    {
        static readonly EffectCatalog Rules = new EffectCatalog("v1",new[]{
            new EffectDefinition("boost","speed",StatOperation.Flat,1,EffectLifetime.Timed,duration:5) });
        public InstanceRegistry Items { get; private set; }
        public GridInventory Bag { get; private set; } = new GridInventory("bag",5,3);
        public EffectRegistry Effects { get; private set; }
        public bool Claimed { get; private set; }
        public Expedition(Catalog catalog)
        {
            Items = new InstanceRegistry(catalog.Has);
            Effects = new EffectRegistry(Rules,new MemoryEffectStore(new EffectSnapshot("demo","v1")));
        }
        public string Collect(Catalog data,string id,bool once=false)
        {
            if (once && Claimed) return "claimed";
            if (!data.Has(id)) return "unknown_definition";
            var entry=data[id];
            if (entry.Width>5 || entry.Height>3) return "oversize";
            var next=Items.Fork(); var bag=Bag.Fork();
            var made=next.Create(id,"player");
            if (!made.Success) return made.Code;
            if (bag.AddAuto(made.Item.Id,entry.Width,entry.Height)!=InventoryResult.Ok) return "bag_full";
            Items=next; Bag=bag; Claimed |= once;
            return "ok";
        }
        public string Remove(string key)
        {
            if (!Items.Find(key,out var item)) return "select_item";
            var next=Items.Fork(); var bag=Bag.Fork();
            if (bag.Remove(key)!=InventoryResult.Ok || !next.Remove(key,"player",item.Revision).Success)
                return "remove_failed";
            Items=next; Bag=bag;
            return "ok";
        }
        static readonly StatPolicy SpeedPolicy=new StatPolicy("speed",0,10);
        static readonly EffectContext Query=new EffectContext();
        public double Speed => Effects.Evaluate(SpeedPolicy,1,"player",Query).Value;
        public double Remaining => Effects.State.Active.Count==0 ? 0 :
            Effects.State.Active[0].ExpiresAt.Value - Effects.State.Clock;

        // One codec shared by the 2D and 3D views. No transforms or Unity object references.
        public sealed class Codec : ISaveCodec<Expedition>
        {
            readonly Catalog catalog;
            public Codec(Catalog catalog) { this.catalog=catalog; }
            public byte[] Encode(Expedition value)
            {
                using var bytes=new MemoryStream();
                using var w=new BinaryWriter(bytes,Encoding.UTF8,true);
                w.Write("starter-catalog-v1"); w.Write(value.Claimed);
                w.Write(value.Items.Version);
                var issued=value.Items.IssuedIds(); w.Write(issued.Length);
                foreach (string id in issued) w.Write(id);
                var live=value.Items.Capture();
                w.Write(live.Count);
                foreach (var pair in live.OrderBy(x=>x.Key,StringComparer.Ordinal))
                {
                    var v=pair.Value;
                    if (!value.Bag.TryGet(v.Id,out var p)) throw new InvalidDataException();
                    w.Write(v.Id); w.Write(v.DefinitionId); w.Write(v.OwnerId); w.Write(v.Revision);
                    w.Write(p.X); w.Write(p.Y); w.Write(p.Width); w.Write(p.Height); w.Write(p.Pinned); w.Write(p.Rotated);
                }
                w.Write(value.Remaining);
                if (value.Remaining>0) w.Write(value.Effects.State.Active[0].Id);
                w.Flush(); return bytes.ToArray();
            }
            public Expedition Decode(byte[] bytes)
            {
                using var stream=new MemoryStream(bytes);
                using var r=new BinaryReader(stream,new UTF8Encoding(false,true));
                if (r.ReadString()!="starter-catalog-v1") throw new InvalidDataException();
                var state=new Expedition(catalog){Claimed=r.ReadBoolean()};
                long version=r.ReadInt64(); int count=r.ReadInt32();
                if (count<0 || count>100000 || version==long.MaxValue) throw new InvalidDataException();
                var history=new string[count];
                for (int i=0;i<count;i++)
                {
                    history[i]=r.ReadString();
                    if (!Guid.TryParseExact(history[i],"N",out _)) throw new InvalidDataException();
                }
                int live=r.ReadInt32();
                if (live<0 || live>15) throw new InvalidDataException();
                var items=new List<(string,string,string,long)>();
                var slots=new List<GridPlacement>();
                for (int i=0;i<live;i++)
                {
                    string id=r.ReadString(), def=r.ReadString(), owner=r.ReadString();
                    if (owner!="player" || !catalog.Has(def)) throw new InvalidDataException();
                    items.Add((id,def,owner,r.ReadInt64()));
                    int x=r.ReadInt32(),y=r.ReadInt32(),w=r.ReadInt32(),h=r.ReadInt32();
                    bool pin=r.ReadBoolean(),rot=r.ReadBoolean();
                    var entry=catalog[def];
                    if (w!=(rot?entry.Height:entry.Width) || h!=(rot?entry.Width:entry.Height)
                        || x<0 || y<0 || w>5 || h>3 || x>5-w || y>3-h) throw new InvalidDataException();
                    slots.Add(new GridPlacement(id,x,y,w,h,pin,true,rot));
                }
                state.Items=InstanceRegistry.Restore(catalog.Has,history,items,version);
                if (state.Bag.Restore(5,3,slots,0)!=InventoryResult.Ok) throw new InvalidDataException();
                double left=r.ReadDouble();
                if (!(left>=0 && left<=5.000000001)) throw new InvalidDataException();
                if (left>0)
                {
                    var effect=new ActiveEffect(r.ReadString(),"boost","demo","player",expiresAt:left);
                    state.Effects=new EffectRegistry(Rules,new MemoryEffectStore(new EffectSnapshot("demo","v1",new[]{effect})));
                }
                if (stream.Position!=stream.Length) throw new InvalidDataException();
                return state;
            }
        }
    }

    public sealed class DemoSession : ISaveState<Expedition>
    {
        public Expedition State { get; private set; }
        public long Version { get; private set; }
        public SaveSession<Expedition> Files { get; }
        public DemoSession(Catalog catalog,string folder)
        {
            State=new Expedition(catalog);
            var pipeline=new SavePipeline<Expedition>("starter-demo",1,new Expedition.Codec(catalog),
                v=>v.Items.Capture().Count==v.Bag.Placements.Count ? SaveDecision.Ok() : SaveDecision.No("inconsistent"));
            Files=new SaveSession<Expedition>(new AtomicSaveFile(folder),pipeline,this);
        }
        public Expedition Capture()=>State;
        public SaveDecision TryReplace(long expectedVersion,Expedition prepared)
        {
            if (expectedVersion!=Version || prepared==null) return SaveDecision.No("stale_memory");
            State=prepared; Version++; return SaveDecision.Ok();
        }
    }
}
