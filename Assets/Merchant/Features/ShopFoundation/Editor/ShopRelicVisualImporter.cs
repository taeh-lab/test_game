using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Merchant.Features.ShopFoundation.Domain;
using UnityEditor;
using UnityEngine;

namespace Merchant.Features.ShopFoundation.Editor
{
    // Presentation bindings stay outside the numeric database and run save snapshot.
    public static class ShopRelicVisualImporter
    {
        public static Dictionary<string, Sprite> Read(ShopDatabase data,
            Func<string, string[], List<Dictionary<string, string>>> rows)
        {
            var result = new Dictionary<string, Sprite>(StringComparer.Ordinal);
            if (!File.Exists(Path.Combine(ShopCsvImporter.Sheets, "relic_visuals.csv"))) return result;
            foreach (var row in rows("relic_visuals", new[] { "relic", "sprite", "sprite_name" }))
            {
                string id = row["relic"], path = row["sprite"], name = row["sprite_name"];
                if (!data.relics.Any(r => r.id == id) || result.ContainsKey(id))
                    throw new InvalidDataException("Unknown/duplicate relic visual: " + id);
                if (!path.StartsWith("Assets/Merchant/Art/", StringComparison.Ordinal) || path.Contains("..") || path.Contains('\\'))
                    throw new InvalidDataException("Relic sprite must remain in Merchant/Art: " + path);
                var sprites = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>()
                    .Where(s => string.IsNullOrEmpty(name) || s.name == name).ToArray();
                if (sprites.Length != 1)
                    throw new InvalidDataException("Relic sprite must resolve exactly once (specify sprite_name for a sheet): " + id + " / " + path);
                result.Add(id, sprites[0]);
            }
            return result;
        }
    }
}
