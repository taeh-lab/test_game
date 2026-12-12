using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text;

namespace StarterKit.Features.Saving.Serialization
{
    // Logical sections in ONE atomic document; not independently committed feature files.
    public sealed class SaveBundle
    {
        public IReadOnlyDictionary<string, SaveDocument> Sections { get; }
        public SaveBundle(IEnumerable<SaveDocument> sections)
        {
            var map = (sections ?? throw new ArgumentNullException(nameof(sections))).ToDictionary(x => x.TypeId, StringComparer.Ordinal);
            if (map.Count < 1 || map.Count > 128) throw new ArgumentException("Invalid section count.");
            Sections = new ReadOnlyDictionary<string, SaveDocument>(map);
        }
    }
    public sealed class SaveBundleCodec : ISaveCodec<SaveBundle>
    {
        static readonly UTF8Encoding Utf8 = new UTF8Encoding(false, true);
        public byte[] Encode(SaveBundle bundle)
        {
            using (var stream = new MemoryStream()) using (var writer = new BinaryWriter(stream, Utf8, true))
            {
                writer.Write(bundle.Sections.Count);
                foreach (var section in bundle.Sections.OrderBy(x => x.Key, StringComparer.Ordinal).Select(x => x.Value))
                { RecordEnvelope.WriteBytes(writer, Utf8.GetBytes(section.TypeId)); writer.Write(section.Schema); RecordEnvelope.WriteBytes(writer, section.CopyPayload()); if (stream.Length > SaveDocument.MaximumPayload) throw new InvalidDataException("Bundle too large."); }
                return stream.ToArray();
            }
        }
        public SaveBundle Decode(byte[] bytes)
        {
            if (bytes == null || bytes.Length > SaveDocument.MaximumPayload) throw new InvalidDataException("Bundle too large.");
            using (var stream = new MemoryStream(bytes)) using (var reader = new BinaryReader(stream, Utf8))
            {
                int count = reader.ReadInt32(); if (count < 1 || count > 128) throw new InvalidDataException("Invalid section count.");
                var sections = new List<SaveDocument>();
                for (int i = 0; i < count; i++) { string id = Utf8.GetString(RecordEnvelope.ReadBytes(reader, 512)); int schema = reader.ReadInt32(); sections.Add(new SaveDocument(id, schema, RecordEnvelope.ReadBytes(reader, SaveDocument.MaximumPayload))); }
                if (stream.Position != stream.Length) throw new InvalidDataException("Trailing bundle data.");
                return new SaveBundle(sections);
            }
        }
    }
}
