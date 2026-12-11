using System;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;

namespace LastForge.Game
{
    [DataContract]
    public sealed class MenuPreferences
    {
        [DataMember(IsRequired=true)] public int version = 1;
        [DataMember(IsRequired=true)] public float volume = 1;
        [DataMember(IsRequired=true)] public bool fullscreen;
        [DataMember(IsRequired=true)] public int fps = 60;
        [DataMember(IsRequired=true)] public string language = "ko";
        public MenuPreferences Copy() => (MenuPreferences)MemberwiseClone();
        public void Validate()
        {
            if (version != 1 || float.IsNaN(volume) || volume < 0 || volume > 1 ||
                (fps != 60 && fps != 120) || (language != "ko" && language != "en"))
                throw new InvalidDataException("Invalid menu settings.");
        }
    }

    public sealed class MenuSettingsStore
    {
        private readonly string path;
        public MenuSettingsStore(string directory) { path = Path.Combine(directory, "menu-settings.json"); }

        public MenuPreferences Load()
        {
            try
            {
                using (var stream = File.OpenRead(path))
                {
                    var data = (MenuPreferences)new DataContractJsonSerializer(typeof(MenuPreferences)).ReadObject(stream);
                    if (data == null) throw new InvalidDataException("Empty settings.");
                    data.Validate();
                    return data;
                }
            }
            catch (FileNotFoundException) { return new MenuPreferences(); }
            catch (DirectoryNotFoundException) { return new MenuPreferences(); }
        }

        public void Save(MenuPreferences data)
        {
            data.Validate();
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            using (var guard = new FileStream(path+".lock", FileMode.OpenOrCreate, FileAccess.Write, FileShare.None))
            {
                Load(); // Refuse to overwrite corrupt or newer data.
                string temporary = path+"."+Guid.NewGuid().ToString("N")+".tmp";
                try
                {
                    using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write))
                    {
                        new DataContractJsonSerializer(typeof(MenuPreferences)).WriteObject(stream, data);
                        stream.Flush(true);
                    }
                    if (File.Exists(path)) File.Replace(temporary,path,path+".bak");
                    else File.Move(temporary,path);
                }
                finally { if (File.Exists(temporary)) File.Delete(temporary); }
            }
        }
    }
}