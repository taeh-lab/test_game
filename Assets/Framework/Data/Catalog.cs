using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace StarterKit.Data
{
    // Intentionally small UTF-8 dialect. Embedded commas and multiline cells are rejected.
    public sealed class Catalog
    {
        public readonly struct Entry
        {
            public readonly string Id, NameKey, View;
            public readonly int Width, Height;
            internal Entry(string[] row)
            {
                Id = row[0]; NameKey = row[1]; View = row[2];
                Width = int.Parse(row[3]); Height = int.Parse(row[4]);
            }
        }
        readonly Dictionary<string, Entry> items = new Dictionary<string, Entry>();
        readonly Dictionary<string, string[]> labels;
        readonly string[] languages;
        public IReadOnlyList<Entry> Entries { get; }
        public IReadOnlyList<string> Languages => Array.AsReadOnly(languages);
        public Entry this[string id] => items[id];
        public bool Has(string id) => id != null && items.ContainsKey(id);
        public string Text(string key, string locale)
        {
            if (!labels.TryGetValue(key, out var row)) return key;
            int index = Array.IndexOf(languages, locale);
            return index < 0 || row[index+1].Length == 0 ? row[1] : row[index+1];
        }
        static IEnumerable<string[]> Rows(string text, string file, int columns)
        {
            using var input = new StringReader(text.TrimStart('\uFEFF'));
            string line; int number = 0;
            while ((line = input.ReadLine()) != null)
            {
                number++;
                var cells = line.Split(',');
                if (cells.Length != columns || line.Contains("\"") || cells.Any(c => c.Trim()!=c))
                    throw new FormatException($"{file} line {number}: columns");
                yield return cells;
            }
        }
        public Catalog(string definitions, string translations)
        {
            var header = translations.TrimStart('\uFEFF').Split('\n')[0].TrimEnd('\r').Split(',');
            languages = header.Skip(1).ToArray();
            if (header[0]!="key" || languages.Length==0 || languages.Any(string.IsNullOrWhiteSpace) ||
                languages.Distinct().Count()!=languages.Length) throw new FormatException("labels.csv header");
            labels = new Dictionary<string,string[]>();
            int n=1;
            foreach (var row in Rows(translations,"labels.csv",header.Length).Skip(1))
            {
                n++;
                if (row[0]=="" || row[1]=="" || labels.ContainsKey(row[0]))
                    throw new FormatException($"labels.csv line {n}: key/default");
                labels.Add(row[0],row);
            }
            if (definitions.TrimStart('\uFEFF').Split('\n')[0].TrimEnd('\r')!="id,name_key,view_key,width,height")
                throw new FormatException("items.csv header");
            var all=new List<Entry>(); n=1;
            foreach (var r in Rows(definitions,"items.csv",5).Skip(1))
            {
                n++;
                if (!Regex.IsMatch(r[0],"^[a-z0-9_]+$") || items.ContainsKey(r[0]) || !labels.ContainsKey(r[1])
                    || !Regex.IsMatch(r[2],"^[a-z0-9_]+$") || !int.TryParse(r[3],out int w) || w<1
                    || !int.TryParse(r[4],out int h) || h<1)
                    throw new FormatException($"items.csv line {n}: id, keys or size");
                var item=new Entry(r); items.Add(item.Id,item); all.Add(item);
            }
            if (all.Count==0) throw new FormatException("items.csv empty");
            Entries=all.AsReadOnly();
        }
    }

    public sealed class LogicalClock
    {
        public bool Paused { get; set; }
        public double Speed { get; set; } = 1;
        public double Step(double seconds)
        {
            double delta = seconds * Speed;
            if (seconds<0 || Speed<0 || double.IsInfinity(delta) || double.IsNaN(delta))
                throw new ArgumentOutOfRangeException();
            return Paused ? 0 : delta;
        }
    }
}
