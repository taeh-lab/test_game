using System;
using System.Linq;
using Merchant.Features.ShopFoundation.Domain;
using UnityEngine;

namespace Merchant.Features.ShopFoundation
{
    [Serializable]public sealed class SpriteBinding { public string key;public Sprite sprite; }
    public sealed class ShopCatalog:ScriptableObject
    {
        public ShopDatabase database=new ShopDatabase();public SpriteBinding[] sprites=Array.Empty<SpriteBinding>();
        public Sprite Sprite(string key)=>sprites.FirstOrDefault(b=>b.key==key)?.sprite;
        public ShopDatabase Snapshot()=>JsonUtility.FromJson<ShopDatabase>(JsonUtility.ToJson(database));
    }
    public static class JsonCopy
    {
        public static T Copy<T>(T value)=>JsonUtility.FromJson<T>(JsonUtility.ToJson(value));
    }
}
