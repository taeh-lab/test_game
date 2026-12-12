using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace StarterKit.Features.Saving.Serialization
{
    public static class RecordEnvelope
    {
        public const int MaximumFile = 4 * 1024 * 1024;
        static readonly byte[] Magic = Encoding.ASCII.GetBytes("MRC_SAVE");
        static readonly UTF8Encoding Utf8 = new UTF8Encoding(false, true);
        public static void WriteBytes(BinaryWriter writer, byte[] bytes) { writer.Write(bytes.Length); writer.Write(bytes); }
        public static byte[] ReadBytes(BinaryReader reader, int limit)
        {
            int length = reader.ReadInt32(); if (length < 0 || length > limit || length > reader.BaseStream.Length - reader.BaseStream.Position) throw new InvalidDataException("Invalid bounded field.");
            return reader.ReadBytes(length);
        }
        public static byte[] Encode(SaveRecord record)
        {
            byte[] body;
            using (var stream = new MemoryStream()) using (var writer = new BinaryWriter(stream, Utf8, true))
            {
                writer.Write(1); writer.Write(record.Document.Schema); writer.Write(record.Stamp.Revision); writer.Write(record.Stamp.Token.ToByteArray());
                WriteBytes(writer, Utf8.GetBytes(record.Document.TypeId)); WriteBytes(writer, record.Document.CopyPayload()); body = stream.ToArray();
            }
            if (body.Length + 40 > MaximumFile) throw new InvalidDataException("Save too large.");
            using (var stream = new MemoryStream()) using (var writer = new BinaryWriter(stream)) using (var hash = SHA256.Create())
            { writer.Write(Magic); writer.Write(body); writer.Write(hash.ComputeHash(body)); return stream.ToArray(); }
        }
        public static SaveReadResult Decode(byte[] bytes)
        {
            if (bytes == null || bytes.Length > MaximumFile) return new SaveReadResult(SaveDecision.No("too_large"));
            if (bytes.Length < 80 || !bytes.Take(8).SequenceEqual(Magic)) return new SaveReadResult(SaveDecision.No("corrupt_save"));
            try
            {
                var body = bytes.Skip(8).Take(bytes.Length - 40).ToArray(); var checksum = bytes.Skip(bytes.Length - 32).ToArray();
                using (var sha = SHA256.Create()) if (!sha.ComputeHash(body).SequenceEqual(checksum)) return new SaveReadResult(SaveDecision.No("checksum_mismatch"));
                using (var stream = new MemoryStream(body)) using (var reader = new BinaryReader(stream, Utf8))
                {
                    if (reader.ReadInt32() != 1) return new SaveReadResult(SaveDecision.No("future_format"));
                    int schema = reader.ReadInt32(); long revision = reader.ReadInt64(); var token = new Guid(reader.ReadBytes(16));
                    string type = Utf8.GetString(ReadBytes(reader, 512)); var payload = ReadBytes(reader, SaveDocument.MaximumPayload);
                    if (stream.Position != stream.Length) throw new InvalidDataException("Trailing payload.");
                    return new SaveReadResult(SaveDecision.Ok(), new SaveRecord(new SaveDocument(type, schema, payload), new SaveStamp(revision, token)));
                }
            }
            catch { return new SaveReadResult(SaveDecision.No("corrupt_save")); }
        }
    }
}
