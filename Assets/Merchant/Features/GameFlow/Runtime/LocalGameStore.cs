using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace Merchant.Features.GameFlow
{
    [Serializable] public sealed class RunCommand { public string action, item; public int slot; }
    [Serializable] public sealed class SavedPosition { public string item; public float x, y; }
    [Serializable] public sealed class SavedRun
    {
        public string runId, configurationHash, checkpoint;
        public int initialGold, minimumReward, pointsPerPaidDay;
        public List<RunCommand> commands = new List<RunCommand>();
        public List<SavedPosition> positions = new List<SavedPosition>();
    }
    [Serializable] public sealed class MetaProgress
    {
        public int points;
        public bool starterPerk;
        public List<string> rewardedRuns = new List<string>();
    }
    [Serializable] public sealed class GameSave
    {
        public int version = 1, revision;
        public MetaProgress meta = new MetaProgress();
        public SavedRun run;
        public static GameSave Copy(GameSave value) => JsonUtility.FromJson<GameSave>(JsonUtility.ToJson(value));
    }

    // Run and inheritance are one atomic envelope so an awarded run cannot be claimed twice.
    public sealed class LocalGameStore
    {
        [Serializable] sealed class Document { public int version = 1; public string payload, sha256; }
        readonly string folder;
        public string PathName => Path.Combine(folder, "game.json");
        public bool Exists => File.Exists(PathName) || File.Exists(PathName + ".bak");
        public bool HasBackup => File.Exists(PathName + ".bak");
        public LocalGameStore(string directory) { folder = Path.GetFullPath(directory); }
        public static string Hash(string value)
        {
            using (var sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(value))).Replace("-", "").ToLowerInvariant();
        }
        static void Validate(GameSave s)
        {
            if (s == null || s.version != 1 || s.revision < 0 || s.meta == null || s.meta.points < 0 || s.meta.rewardedRuns == null ||
                s.meta.rewardedRuns.Count > 100000 || s.meta.rewardedRuns.Any(id => !Guid.TryParseExact(id,"N",out _)) ||
                s.meta.rewardedRuns.Distinct(StringComparer.Ordinal).Count() != s.meta.rewardedRuns.Count) throw new InvalidDataException("Invalid save/profile version or values");
            var r = s.run; if (r == null) return;
            if (!Guid.TryParseExact(r.runId,"N",out _) || string.IsNullOrEmpty(r.configurationHash) || r.configurationHash.Length != 64 ||
                string.IsNullOrEmpty(r.checkpoint) || r.initialGold < 0 || r.minimumReward < 0 || r.pointsPerPaidDay < 0 ||
                r.commands == null || r.commands.Count > 20000 || r.positions == null || r.positions.Count > 256 ||
                r.commands.Any(c => c == null || !new[]{"next","buy","sell","reject","store","counter","end","day"}.Contains(c.action)) ||
                r.positions.Any(p => p == null || string.IsNullOrEmpty(p.item) || float.IsNaN(p.x) || float.IsInfinity(p.x) || float.IsNaN(p.y) || float.IsInfinity(p.y)) ||
                r.positions.Select(p=>p.item).Distinct(StringComparer.Ordinal).Count() != r.positions.Count)
                throw new InvalidDataException("Invalid run data");
        }
        GameSave Read(string path)
        {
            var f = new FileInfo(path); if (f.Length > 4 * 1024 * 1024) throw new InvalidDataException("Save exceeds 4 MiB");
            var d = JsonUtility.FromJson<Document>(File.ReadAllText(path));
            if (d == null || d.version != 1 || d.payload == null || d.sha256 != Hash(d.payload)) throw new InvalidDataException("Save checksum/version mismatch");
            var s = JsonUtility.FromJson<GameSave>(d.payload); Validate(s); return s;
        }
        public bool TryLoad(out GameSave data, out string error)
        {
            try {
                if (!File.Exists(PathName)) {
                    if (HasBackup) throw new InvalidDataException("Primary save is missing. Restore backup first.");
                    data = new GameSave();
                } else data = Read(PathName);
                error = null; return true;
            } catch (Exception e) { data = null; error = e.Message; return false; }
        }
        public bool Commit(GameSave candidate, int expectedRevision, out string error)
        {
            string temp = null;
            try {
                Directory.CreateDirectory(folder);
                using (var guard = new FileStream(PathName + ".lock", FileMode.OpenOrCreate, FileAccess.Write, FileShare.None)) {
                    if (!TryLoad(out var previous, out var failure)) throw new IOException(failure);
                    if (previous.revision != expectedRevision) throw new IOException("Save changed in another session. Return to title and reload.");
                    candidate.revision = checked(expectedRevision + 1); Validate(candidate);
                    var payload = JsonUtility.ToJson(candidate);
                    var bytes = Encoding.UTF8.GetBytes(JsonUtility.ToJson(new Document { payload = payload, sha256 = Hash(payload) },true));
                    if (bytes.Length > 4*1024*1024) throw new InvalidDataException("Save exceeds 4 MiB");
                    temp = Path.Combine(folder, "game." + Guid.NewGuid().ToString("N") + ".tmp");
                    using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None)) { stream.Write(bytes,0,bytes.Length); stream.Flush(true); }
                    if (File.Exists(PathName)) File.Replace(temp,PathName,PathName+".bak"); else File.Move(temp,PathName);
                }
                error = null; return true;
            } catch (Exception e) { error = e.Message; return false; }
            finally { if (temp != null && File.Exists(temp)) { try { File.Delete(temp); } catch (Exception) { } } }
        }
        public bool RestoreBackup(out string error)
        {
            string temp = null;
            try {
                using (var guard = new FileStream(PathName+".lock",FileMode.OpenOrCreate,FileAccess.Write,FileShare.None)) {
                    Read(PathName+".bak");
                    if (File.Exists(PathName)) File.Copy(PathName,PathName+".preserved."+Guid.NewGuid().ToString("N"));
                    temp=Path.Combine(folder,"restore."+Guid.NewGuid().ToString("N")+".tmp"); File.Copy(PathName+".bak",temp);
                    if (File.Exists(PathName)) File.Replace(temp,PathName,null); else File.Move(temp,PathName);
                }
                error=null; return true;
            } catch(Exception e) { error=e.Message; return false; }
            finally { if(temp!=null && File.Exists(temp)) { try { File.Delete(temp); } catch(Exception) { } } }
        }
    }
}
