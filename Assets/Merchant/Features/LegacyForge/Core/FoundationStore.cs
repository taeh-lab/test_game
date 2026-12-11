using System;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;

namespace LastForge.Foundation
{
    [DataContract]
    public sealed class Preferences
    {
        [DataMember(IsRequired = true)] public int version = 1;
        [DataMember(IsRequired = true)] public string language = "ko";
        [DataMember(IsRequired = true)] public bool showGold = true;

        public void Validate()
        {
            if (version != 1 || (language != "ko" && language != "en"))
                throw new InvalidDataException("Unsupported settings.");
        }
    }

    [DataContract]
    internal sealed class Progress
    {
        [DataMember(IsRequired = true)] public int version = 1;
        [DataMember(IsRequired = true)] public int gold;
        [DataMember(IsRequired = true)] public int food;
        [DataMember(IsRequired = true)] public bool hasSword;

        public InventoryManager ToInventory()
        {
            if (version != 1) throw new InvalidDataException("Unsupported progress version.");
            return new InventoryManager(gold, food, hasSword);
        }
    }

    public sealed class FoundationStore
    {
        private readonly string root;
        public FoundationStore(string root) { this.root = root; }

        private static T Read<T>(string path) where T : class
        {
            using (var file = File.OpenRead(path))
                return (T)new DataContractJsonSerializer(typeof(T)).ReadObject(file)
                    ?? throw new InvalidDataException("Empty record.");
        }

        public Preferences LoadSettings()
        {
            var path = Path.Combine(root, "settings.json");
            Preferences value;
            try { value = Read<Preferences>(path); }
            catch (FileNotFoundException) { return new Preferences(); }
            catch (DirectoryNotFoundException) { return new Preferences(); }
            value.Validate();
            return value;
        }

        public InventoryManager LoadProgress() => Read<Progress>(Path.Combine(root, "progress.json")).ToInventory();

        public void SaveSettings(Preferences value)
        {
            value.Validate();
            Write("settings.json", value, existing => existing.Validate());
        }

        public void SaveProgress(InventoryManager state)
        {
            Write("progress.json", new Progress { gold = state.Gold, food = state.Food, hasSword = state.HasSword },
                existing => existing.ToInventory());
        }

        private void Write<T>(string name, T value, Action<T> validate) where T : class
        {
            Directory.CreateDirectory(root);
            string path = Path.Combine(root, name);
            string temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            using (var guard = new FileStream(path + ".lock", FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None))
            {
                bool exists = File.Exists(path);
                if (exists) validate(Read<T>(path));
                try
                {
                    using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                    {
                        new DataContractJsonSerializer(typeof(T)).WriteObject(stream, value);
                        stream.Flush(true);
                    }
                    if (exists) File.Replace(temp, path, path + ".bak");
                    else File.Move(temp, path);
                }
                finally { if (File.Exists(temp)) File.Delete(temp); }
            }
        }
    }
}