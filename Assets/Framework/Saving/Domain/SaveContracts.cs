using System;
using System.Collections.Generic;

namespace StarterKit.Features.Saving
{
    public readonly struct SaveDecision
    {
        public readonly bool Success;
        public readonly string Code;
        SaveDecision(bool success, string code) { Success = success; Code = code; }
        public static SaveDecision Ok() => new SaveDecision(true, "ok");
        public static SaveDecision No(string code) => new SaveDecision(false, string.IsNullOrWhiteSpace(code) ? "failed" : code);
    }
    public readonly struct SaveStamp : IEquatable<SaveStamp>
    {
        public readonly long Revision;
        public readonly Guid Token;
        public static SaveStamp Missing => default;
        public bool IsMissing => Revision == 0 && Token == Guid.Empty;
        public SaveStamp(long revision, Guid token)
        { if (revision < 1 || token == Guid.Empty) throw new ArgumentException("Invalid save stamp."); Revision = revision; Token = token; }
        public bool Equals(SaveStamp other) => Revision == other.Revision && Token == other.Token;
        public override bool Equals(object obj) => obj is SaveStamp stamp && Equals(stamp);
        public override int GetHashCode() => Revision.GetHashCode() ^ Token.GetHashCode();
    }
    public sealed class SaveDocument
    {
        public const int MaximumPayload = 4 * 1024 * 1024;
        readonly byte[] payload;
        public string TypeId { get; }
        public int Schema { get; }
        public SaveDocument(string typeId, int schema, byte[] payload)
        {
            if (string.IsNullOrWhiteSpace(typeId) || typeId.Length > 128 || schema < 1 || payload == null || payload.Length > MaximumPayload) throw new ArgumentException("Invalid save document.");
            TypeId = typeId; Schema = schema; this.payload = (byte[])payload.Clone();
        }
        public byte[] CopyPayload() => (byte[])payload.Clone();
    }
    public sealed class SaveRecord
    {
        public SaveDocument Document { get; }
        public SaveStamp Stamp { get; }
        public SaveRecord(SaveDocument document, SaveStamp stamp)
        { if (document == null || stamp.IsMissing) throw new ArgumentException("Record requires document/stamp."); Document = document; Stamp = stamp; }
    }
    public readonly struct SaveReadResult
    {
        public readonly SaveDecision Decision;
        public readonly SaveRecord Record;
        public SaveReadResult(SaveDecision decision, SaveRecord record = null) { Decision = decision; Record = record; }
    }
    public interface ISaveStore
    {
        SaveReadResult Read();
        SaveReadResult Write(SaveDocument document, SaveStamp expected);
        // Recovery changes disk only. Caller must explicitly load before applying recovered data.
        SaveReadResult Recover(string expectedType, int maximumSchema, Func<SaveRecord, SaveDecision> validateBackup);
    }
    public interface ISaveCodec<T> { byte[] Encode(T value); T Decode(byte[] bytes); }
    public sealed class SaveMigration
    {
        public int From { get; }
        public Func<byte[], byte[]> Convert { get; }
        public SaveMigration(int from, Func<byte[], byte[]> convert) { if (from < 1 || convert == null) throw new ArgumentException("Migration required."); From = from; Convert = convert; }
    }
    // Data-specific codec/validation/migration are injected. Never writes a file or applies live state.
    public sealed class SavePipeline<T>
    {
        readonly ISaveCodec<T> codec;
        readonly Func<T, SaveDecision> validate;
        readonly Dictionary<int, SaveMigration> migrations = new Dictionary<int, SaveMigration>();
        public string TypeId { get; }
        public int CurrentSchema { get; }
        public SavePipeline(string typeId, int schema, ISaveCodec<T> codec, Func<T, SaveDecision> validate, IEnumerable<SaveMigration> migrations = null)
        {
            if (string.IsNullOrWhiteSpace(typeId) || schema < 1 || codec == null || validate == null) throw new ArgumentException("Pipeline required.");
            TypeId = typeId; CurrentSchema = schema; this.codec = codec; this.validate = validate;
            if (migrations != null) foreach (var migration in migrations) { if (migration == null || migration.From >= schema) throw new ArgumentException("Invalid migration step."); this.migrations.Add(migration.From, migration); }
        }
        public SaveDecision Encode(T value, out SaveDocument document)
        {
            document = null;
            try { var valid = validate(value); if (!valid.Success) return valid; document = new SaveDocument(TypeId, CurrentSchema, codec.Encode(value)); return SaveDecision.Ok(); }
            catch { return SaveDecision.No("encode_failed"); }
        }
        public SaveDecision Decode(SaveDocument document, out T value)
        {
            value = default;
            if (document == null || document.TypeId != TypeId) return SaveDecision.No("wrong_document");
            if (document.Schema > CurrentSchema) return SaveDecision.No("future_schema");
            try
            {
                var bytes = document.CopyPayload();
                for (int version = document.Schema; version < CurrentSchema; version++)
                {
                    if (!migrations.TryGetValue(version, out var migration)) return SaveDecision.No("migration_missing");
                    bytes = migration.Convert((byte[])bytes.Clone());
                    if (bytes == null || bytes.Length > SaveDocument.MaximumPayload) return SaveDecision.No("migration_failed");
                }
                var prepared = codec.Decode(bytes); var valid = validate(prepared);
                if (!valid.Success) return valid;
                value = prepared; return SaveDecision.Ok();
            }
            catch { return SaveDecision.No("decode_failed"); }
        }
    }
    public interface ISaveState<T>
    {
        long Version { get; }
        T Capture();
        SaveDecision TryReplace(long expectedVersion, T prepared);
    }
    // One aggregate pointer swap. Do not emulate this with several applying callbacks.
    public sealed class MemorySaveState<T> : ISaveState<T>
    {
        readonly object sync = new object(); readonly Func<T, T> clone;
        T value; long version;
        public MemorySaveState(T initial, Func<T, T> clone) { this.clone = clone ?? throw new ArgumentNullException(nameof(clone)); value = clone(initial); }
        public long Version { get { lock (sync) return version; } }
        public T Capture() { lock (sync) return clone(value); }
        public SaveDecision TryReplace(long expectedVersion, T prepared)
        {
            lock (sync)
            {
                if (version != expectedVersion) return SaveDecision.No("stale_memory");
                try { long next = checked(version + 1); var copy = clone(prepared); value = copy; version = next; return SaveDecision.Ok(); }
                catch { return SaveDecision.No("restore_failed"); }
            }
        }
    }
    public interface ISaveEndpoint
    {
        event Action Changed;
        SaveStamp Stamp { get; }
        long MemoryVersion { get; }
        bool RequiresLoad { get; }
        SaveDecision Save();
        SaveDecision Load();
        SaveDecision Recover();
    }
}
