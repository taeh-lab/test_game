using System;
using System.IO;
using System.Text.RegularExpressions;
using StarterKit.Features.Saving.Serialization;

namespace StarterKit.Features.Saving.Files
{
    public interface ISaveCommitGate { SaveDecision BeforeReplace(SaveRecord candidate); }
    public sealed class AtomicSaveFile : ISaveStore
    {
        readonly object sync = new object(); readonly ISaveCommitGate gate; bool writing;
        public string DirectoryPath { get; }
        public string PrimaryPath { get; }
        public string BackupPath => PrimaryPath + ".bak";
        public AtomicSaveFile(string directory, string filename = "checkpoint.sav", ISaveCommitGate gate = null)
        {
            if (string.IsNullOrWhiteSpace(directory) || filename == null || !Regex.IsMatch(filename, "^[A-Za-z0-9_-]{1,64}\\.sav$")) throw new ArgumentException("Use an explicit directory and simple save filename.");
            DirectoryPath = Path.GetFullPath(directory); PrimaryPath = Path.Combine(DirectoryPath, filename); this.gate = gate;
        }
        SaveReadResult ReadFile(string path)
        {
            try
            {
                using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete))
                {
                    if (stream.Length > RecordEnvelope.MaximumFile) return Fail("too_large");
                    var bytes = new byte[(int)stream.Length]; int read = 0;
                    while (read < bytes.Length) { int count = stream.Read(bytes, read, bytes.Length - read); if (count == 0) return Fail("corrupt_save"); read += count; }
                    return RecordEnvelope.Decode(bytes);
                }
            }
            catch (FileNotFoundException) { return Fail("not_found"); }
            catch (DirectoryNotFoundException) { return Fail("not_found"); }
            catch { return Fail("io_error"); }
        }
        static SaveReadResult Fail(string code) => new SaveReadResult(SaveDecision.No(code));
        public SaveReadResult Read()
        {
            var result = ReadFile(PrimaryPath);
            return result.Decision.Code == "not_found" && File.Exists(BackupPath) ? Fail("primary_missing") : result;
        }
        public SaveReadResult Write(SaveDocument document, SaveStamp expected)
        {
            lock (sync)
            {
                if (writing) return Fail("store_busy"); writing = true;
                try
                {
                    Directory.CreateDirectory(DirectoryPath);
                    using (var guard = new FileStream(PrimaryPath + ".lock", FileMode.OpenOrCreate, FileAccess.Write, FileShare.None))
                    {
                        var previous = Read(); long revision = 0;
                        if (previous.Decision.Success)
                        {
                            if (!previous.Record.Stamp.Equals(expected)) return Fail("stale_save");
                            if (document == null || document.TypeId != previous.Record.Document.TypeId) return Fail("wrong_document");
                            if (document.Schema < previous.Record.Document.Schema) return Fail("future_schema");
                            revision = previous.Record.Stamp.Revision;
                        }
                        else if (previous.Decision.Code != "not_found") return previous;
                        else if (!expected.IsMissing) return Fail("stale_save");
                        if (document == null) return Fail("invalid_document");
                        var record = new SaveRecord(document, new SaveStamp(checked(revision + 1), Guid.NewGuid()));
                        return Replace(record, true);
                    }
                }
                catch (OverflowException) { return Fail("revision_overflow"); }
                catch { return Fail("io_error"); }
                finally { writing = false; }
            }
        }
        SaveReadResult Replace(SaveRecord record, bool makeBackup)
        {
            string temporary = null;
            try
            {
                byte[] bytes = RecordEnvelope.Encode(record);
                temporary = Path.Combine(DirectoryPath, "write-" + Guid.NewGuid().ToString("N") + ".tmp");
                using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None)) { stream.Write(bytes, 0, bytes.Length); stream.Flush(true); }
                if (gate != null) { var decision = gate.BeforeReplace(record); if (!decision.Success) return new SaveReadResult(decision); }
                if (File.Exists(PrimaryPath)) File.Replace(temporary, PrimaryPath, makeBackup ? BackupPath : null); else File.Move(temporary, PrimaryPath);
                return new SaveReadResult(SaveDecision.Ok(), record);
            }
            catch (InvalidDataException) { return Fail("too_large"); }
            catch { return Fail("io_error"); }
            finally { if (temporary != null && File.Exists(temporary)) try { File.Delete(temporary); } catch { } }
        }
        public SaveReadResult Recover(string expectedType, int maximumSchema, Func<SaveRecord, SaveDecision> validateBackup)
        {
            lock (sync)
            {
                if (writing) return Fail("store_busy"); writing = true;
                try
                {
                    if (validateBackup == null || maximumSchema < 1) return Fail("invalid_recovery");
                    using (var guard = new FileStream(PrimaryPath + ".lock", FileMode.OpenOrCreate, FileAccess.Write, FileShare.None))
                    {
                        var backup = ReadFile(BackupPath); if (!backup.Decision.Success) return backup;
                        if (backup.Record.Document.TypeId != expectedType) return Fail("wrong_document");
                        if (backup.Record.Document.Schema > maximumSchema) return Fail("future_schema");
                        var valid = validateBackup(backup.Record); if (!valid.Success) return new SaveReadResult(valid);
                        var current = ReadFile(PrimaryPath);
                        if (current.Decision.Code == "future_format" || current.Decision.Code == "too_large" || current.Decision.Code == "io_error") return current;
                        long revision = backup.Record.Stamp.Revision;
                        if (current.Decision.Success)
                        {
                            if (current.Record.Document.TypeId != expectedType) return Fail("wrong_document");
                            if (current.Record.Document.Schema > maximumSchema) return Fail("future_schema");
                            revision = Math.Max(revision, current.Record.Stamp.Revision);
                        }
                        if (File.Exists(PrimaryPath)) File.Copy(PrimaryPath, PrimaryPath + ".preserved." + Guid.NewGuid().ToString("N"));
                        return Replace(new SaveRecord(backup.Record.Document, new SaveStamp(checked(revision + 1), Guid.NewGuid())), false);
                    }
                }
                catch (OverflowException) { return Fail("revision_overflow"); }
                catch { return Fail("io_error"); }
                finally { writing = false; }
            }
        }
    }
}
