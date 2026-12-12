using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using StarterKit.Features.Saving.Files;
using StarterKit.Features.Saving.Serialization;

namespace StarterKit.Features.Saving.Checks
{
    // Scope-limited contract checks. Unique temporary directories; no game/user save discovery.
    public static class SaveChecks
    {
        sealed class IntCodec : ISaveCodec<int>
        { public byte[] Encode(int value) => BitConverter.GetBytes(value); public int Decode(byte[] bytes) { if (bytes.Length != 4) throw new InvalidDataException(); return BitConverter.ToInt32(bytes, 0); } }
        sealed class Gate : ISaveCommitGate
        { public bool Fail; public SaveDecision BeforeReplace(SaveRecord candidate) => Fail ? SaveDecision.No("injected_failure") : SaveDecision.Ok(); }
        sealed class InterveningStore : ISaveStore
        {
            public ISaveStore Inner; public Action DuringRead;
            public SaveReadResult Read() { var x = Inner.Read(); DuringRead(); return x; }
            public SaveReadResult Write(SaveDocument doc, SaveStamp stamp) => Inner.Write(doc, stamp);
            public SaveReadResult Recover(string id, int schema, Func<SaveRecord, SaveDecision> valid) => Inner.Recover(id, schema, valid);
        }
        static SaveDocument Doc(int value, int schema = 1) => new SaveDocument("test", schema, BitConverter.GetBytes(value));
        static SavePipeline<int> Pipeline(int schema = 1, SaveMigration[] migrations = null) => new SavePipeline<int>("test", schema, new IntCodec(), x => x >= 0 ? SaveDecision.Ok() : SaveDecision.No("negative"), migrations);
        public static string Run()
        {
            int count = 0; Action<bool, string> check = (valid, label) => { if (!valid) throw new InvalidOperationException(label); count++; };
            var root = Path.Combine(Path.GetTempPath(), "StarterSavingChecks_" + Guid.NewGuid().ToString("N"));
            var gate = new Gate(); var store = new AtomicSaveFile(root, gate: gate);
            var memory = new MemorySaveState<int>(10, x => x); var session = new SaveSession<int>(store, Pipeline(), memory);
            check(store.Read().Decision.Code == "not_found", "missing file");
            check(session.Load().Code == "not_found" && memory.Capture() == 10, "missing load preserves memory");
            check(session.Save().Success && session.Stamp.Revision == 1, "first write");
            var firstStamp = session.Stamp; var firstBytes = File.ReadAllBytes(store.PrimaryPath);
            check(!File.Exists(store.BackupPath), "first write no backup");
            memory.TryReplace(memory.Version, 20); check(session.Save().Success && session.Stamp.Revision == 2, "second write");
            check(File.ReadAllBytes(store.BackupPath).SequenceEqual(firstBytes), "backup exact previous file");
            var stableMain = File.ReadAllBytes(store.PrimaryPath); var stableBackup = File.ReadAllBytes(store.BackupPath); var stableStamp = session.Stamp;
            gate.Fail = true; memory.TryReplace(memory.Version, 30); check(session.Save().Code == "injected_failure", "injected disk failure");
            check(File.ReadAllBytes(store.PrimaryPath).SequenceEqual(stableMain) && File.ReadAllBytes(store.BackupPath).SequenceEqual(stableBackup), "failed write preserves both files");
            check(session.Stamp.Equals(stableStamp) && memory.Capture() == 30, "failed write preserves stamp and current edits");
            check(Directory.GetFiles(root, "*.tmp").Length == 0, "temporary cleanup"); gate.Fail = false;
            check(store.Write(Doc(99), firstStamp).Decision.Code == "stale_save", "stale revision rejected");
            check(store.Write(Doc(99), new SaveStamp(stableStamp.Revision, Guid.NewGuid())).Decision.Code == "stale_save", "same revision different token rejected");
            using (var guard = new FileStream(store.PrimaryPath + ".lock", FileMode.OpenOrCreate, FileAccess.Write, FileShare.None))
                check(!session.Save().Success && File.ReadAllBytes(store.PrimaryPath).SequenceEqual(stableMain), "exclusive writer lock");
            var restartedMemory = new MemorySaveState<int>(0, x => x); var restarted = new SaveSession<int>(new AtomicSaveFile(root), Pipeline(), restartedMemory);
            check(restarted.Save().Code == "stale_save" && restarted.RequiresLoad, "new session cannot overwrite existing");
            check(restarted.Save().Code == "load_required", "stale session requires load");
            check(restarted.Load().Success && restartedMemory.Capture() == 20 && !restarted.RequiresLoad, "restart load");
            var concurrent = new InterveningStore { Inner = store, DuringRead = () => memory.TryReplace(memory.Version, 77) };
            var conflicted = new SaveSession<int>(concurrent, Pipeline(), memory);
            check(conflicted.Load().Code == "stale_memory" && memory.Capture() == 77, "load CAS preserves concurrent edit");
            var corrupt = (byte[])stableMain.Clone(); corrupt[20] ^= 1; File.WriteAllBytes(store.PrimaryPath, corrupt);
            check(session.Load().Code == "checksum_mismatch" && memory.Capture() == 77, "metadata corruption preserves memory");
            check(!session.Save().Success && File.ReadAllBytes(store.PrimaryPath).SequenceEqual(corrupt), "corrupt file never overwritten by save");
            check(session.Recover().Success && session.RequiresLoad && memory.Capture() == 77, "recovery disk only");
            check(File.ReadAllBytes(store.BackupPath).SequenceEqual(stableBackup), "recovery preserves backup");
            check(Directory.GetFiles(root, "*.preserved.*").Any(x => File.ReadAllBytes(x).SequenceEqual(corrupt)), "corrupt original preserved");
            check(session.Save().Code == "load_required", "recovery requires load");
            check(session.Load().Success && memory.Capture() == 10, "recovered backup applies only on load");
            check(!session.Stamp.Token.Equals(stableStamp.Token), "recovery token changed");
            check(store.Write(Doc(1), stableStamp).Decision.Code == "stale_save", "recovery ABA protection");
            var before = File.ReadAllBytes(store.PrimaryPath); var beforeBak = File.ReadAllBytes(store.BackupPath);
            check(!store.Recover("test", 1, x => SaveDecision.No("invalid_backup")).Decision.Success && File.ReadAllBytes(store.PrimaryPath).SequenceEqual(before), "backup semantic validation before replace");
            check(File.ReadAllBytes(store.BackupPath).SequenceEqual(beforeBak), "invalid recovery leaves backup");
            var schemaPath = Path.Combine(root, "future"); var futureStore = new AtomicSaveFile(schemaPath);
            var f = futureStore.Write(Doc(1), SaveStamp.Missing); f = futureStore.Write(Doc(2, 9), f.Record.Stamp);
            var futureBytes = File.ReadAllBytes(futureStore.PrimaryPath); var futureMem = new MemorySaveState<int>(42, x => x); var futureSession = new SaveSession<int>(futureStore, Pipeline(), futureMem);
            check(futureSession.Load().Code == "future_schema" && futureMem.Capture() == 42, "future schema rejected without memory change");
            check(futureStore.Write(Doc(2), f.Record.Stamp).Decision.Code == "future_schema", "schema downgrade refused");
            check(futureSession.Recover().Code == "future_schema" && File.ReadAllBytes(futureStore.PrimaryPath).SequenceEqual(futureBytes), "future primary recovery refused");
            var formatBytes = (byte[])futureBytes.Clone(); Array.Copy(BitConverter.GetBytes(9), 0, formatBytes, 8, 4);
            using (var sha = SHA256.Create()) Array.Copy(sha.ComputeHash(formatBytes.Skip(8).Take(formatBytes.Length - 40).ToArray()), 0, formatBytes, formatBytes.Length - 32, 32);
            File.WriteAllBytes(futureStore.PrimaryPath, formatBytes);
            check(futureStore.Read().Decision.Code == "future_format", "future format rejected");
            check(!futureSession.Save().Success && !futureSession.Recover().Success && File.ReadAllBytes(futureStore.PrimaryPath).SequenceEqual(formatBytes), "future format never replaced");
            var migration = Pipeline(3, new[] { new SaveMigration(1, x => BitConverter.GetBytes(BitConverter.ToInt32(x, 0) + 1)), new SaveMigration(2, x => BitConverter.GetBytes(BitConverter.ToInt32(x, 0) + 2)) });
            check(migration.Decode(Doc(5), out var migrated).Success && migrated == 8, "ordered migration chain");
            check(Pipeline(2).Decode(Doc(1), out _).Code == "migration_missing", "missing migration");
            check(Pipeline(2, new[] { new SaveMigration(1, x => null) }).Decode(Doc(1), out _).Code == "migration_failed", "failed migration");
            check(Pipeline().Decode(Doc(-1), out _).Code == "negative", "data validation");
            var invalidStore = new AtomicSaveFile(Path.Combine(root, "invalid")); invalidStore.Write(Doc(-1), SaveStamp.Missing);
            var invalidSession = new SaveSession<int>(invalidStore, Pipeline(), memory); check(invalidSession.Load().Code == "negative" && memory.Capture() == 10, "semantic failure preserves full state");
            var cloneMemory = new MemorySaveState<int>(1, x => x == 9 ? throw new InvalidOperationException() : x);
            check(cloneMemory.TryReplace(0, 9).Code == "restore_failed" && cloneMemory.Capture() == 1 && cloneMemory.Version == 0, "prepare clone failure atomic");
            var observers = new SaveSession<int>(new AtomicSaveFile(Path.Combine(root, "observer")), Pipeline(), memory); int notified = 0; string reentrant = null;
            observers.Changed += () => throw new Exception("observer"); observers.Changed += () => { notified++; reentrant = observers.Save().Code; };
            check(observers.Save().Success && notified == 1 && reentrant == "busy", "observer isolation and reentrancy");
            var bytes = new byte[] { 1, 2, 3 }; var document = new SaveDocument("copy", 1, bytes); bytes[0] = 9; var copy = document.CopyPayload(); copy[1] = 9;
            check(document.CopyPayload().SequenceEqual(new byte[] { 1, 2, 3 }), "document ownership");
            var envelope = RecordEnvelope.Encode(new SaveRecord(Doc(1), new SaveStamp(1, Guid.NewGuid())));
            check(RecordEnvelope.Decode(envelope).Decision.Success, "envelope roundtrip");
            check(!RecordEnvelope.Decode(envelope.Take(60).ToArray()).Decision.Success, "truncated envelope");
            check(RecordEnvelope.Decode(new byte[RecordEnvelope.MaximumFile + 1]).Decision.Code == "too_large", "file size bound");
            var bundleCodec = new SaveBundleCodec(); var bundle = new SaveBundle(new[] { new SaveDocument("b", 1, new byte[] { 2 }), new SaveDocument("a", 2, new byte[] { 1 }) });
            var bundleBytes = bundleCodec.Encode(bundle);
            check(bundleCodec.Decode(bundleBytes).Sections["a"].Schema == 2, "logical section roundtrip");
            check(bundleCodec.Encode(new SaveBundle(bundle.Sections.Values.Reverse())).SequenceEqual(bundleBytes), "deterministic section ordering");
            bool duplicate = false; try { new SaveBundle(new[] { Doc(1), Doc(2) }); } catch { duplicate = true; } check(duplicate, "duplicate section rejection");
            bool trailing = false; try { bundleCodec.Decode(bundleBytes.Concat(new byte[] { 0 }).ToArray()); } catch { trailing = true; } check(trailing, "trailing bundle rejection");
            var backupOnly = new AtomicSaveFile(Path.Combine(root, "backupOnly")); Directory.CreateDirectory(backupOnly.DirectoryPath); File.WriteAllBytes(backupOnly.BackupPath, firstBytes);
            check(backupOnly.Read().Decision.Code == "primary_missing" && !backupOnly.Write(Doc(1), SaveStamp.Missing).Decision.Success, "backup-only requires explicit recovery");
            check(backupOnly.Recover("test", 1, x => SaveDecision.Ok()).Decision.Success, "backup-only recovery");
            return count + " contract checks passed. Isolated evidence: " + root;
        }
    }
}
