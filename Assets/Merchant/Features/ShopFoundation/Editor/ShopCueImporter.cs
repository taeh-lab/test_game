using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Merchant.Features.ShopFoundation.Editor
{
    public static class ShopCueImporter
    {
        public const string Output = "Assets/Merchant/Data/Shop/Generated/FeedbackCues.asset";

        public static FeedbackCue[] Read(Func<string, string[], List<Dictionary<string, string>>> rows)
        {
            var result = rows("feedback", new[] { "id", "event", "clip", "volume", "duration", "pulse", "cooldown" })
                .Select(row =>
                {
                    float F(string key) => float.Parse(row[key], NumberStyles.Float, CultureInfo.InvariantCulture);
                    string path = row["clip"];
                    if (!string.IsNullOrEmpty(path) && !(path.StartsWith("Assets/Merchant/Audio/", StringComparison.Ordinal) ||
                        path.StartsWith("Assets/ThirdParty/Kenney/UIPack/Sounds/", StringComparison.Ordinal)))
                        throw new InvalidDataException("Feedback clip outside approved audio roots");
                    if (path.Contains("..")) throw new InvalidDataException("Invalid clip path");
                    var clip = string.IsNullOrEmpty(path) ? null : AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                    if (!string.IsNullOrEmpty(path) && !clip) throw new InvalidDataException("Missing audio clip: " + path);
                    return new FeedbackCue { id = row["id"], eventName = row["event"], clip = clip,
                        volume = F("volume"), duration = F("duration"), pulse = F("pulse"), cooldown = F("cooldown") };
                }).ToArray();
            if (result.Any(c => string.IsNullOrWhiteSpace(c.id) || c.eventName != "item.appraised" ||
                !Valid(c.volume, 0, 1) || !Valid(c.duration, .05f, 2) || !Valid(c.pulse, 0, .5f) || !Valid(c.cooldown, 0, 10)) ||
                result.Select(c => c.id).Distinct().Count() != result.Length)
                throw new InvalidDataException("Invalid/duplicate feedback cue; this slice supports item.appraised only");
            return result;
        }

        static bool Valid(float n, float min, float max) => !float.IsNaN(n) && !float.IsInfinity(n) && n >= min && n <= max;

        public static void Commit(FeedbackCue[] cues, string sourceHash)
        {
            ShopCsvImporter.Folder("Assets/Merchant/Data/Shop/Generated");
            var asset = AssetDatabase.LoadAssetAtPath<FeedbackCueCatalog>(Output);
            if (!asset)
            {
                asset = ScriptableObject.CreateInstance<FeedbackCueCatalog>();
                asset.cues = cues;asset.sourceHash = sourceHash;AssetDatabase.CreateAsset(asset, Output);
            }
            else
            {
                asset.cues = cues;asset.sourceHash = sourceHash;
                EditorUtility.SetDirty(asset);AssetDatabase.SaveAssetIfDirty(asset);
            }
        }
    }

    [CustomEditor(typeof(FeedbackCueCatalog))]
    public sealed class FeedbackCueCatalogInspector : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            EditorGUILayout.HelpBox("Generated from feedback.csv. Use Import CSV to update.", MessageType.Info);
            EditorGUILayout.LabelField("Cues", ((FeedbackCueCatalog)target).cues.Length.ToString());
        }
    }
}
