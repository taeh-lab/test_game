using System;
using System.IO;
using System.Runtime.Serialization.Json;

namespace LastForge.Game
{
    public sealed class SaveManager
    {
        private readonly string folder;
        private string PathName => Path.Combine(folder, "workshop.json");
        public SaveManager(string folder) { this.folder = folder; }

        public GameManager Continue()
        {
            try
            {
                using (var stream = File.OpenRead(PathName))
                {
                    var state = (GameManager)new DataContractJsonSerializer(typeof(GameManager)).ReadObject(stream);
                    if (state == null) throw new InvalidDataException("빈 저장 파일입니다.");
                    state.Validate();
                    return state;
                }
            }
            catch (FileNotFoundException) { return new GameManager(); }
            catch (DirectoryNotFoundException) { return new GameManager(); }
        }

        public void Commit(GameManager next)
        {
            next.Validate();
            Directory.CreateDirectory(folder);
            using (var guard = new FileStream(PathName + ".lock", FileMode.OpenOrCreate, FileAccess.Write, FileShare.None))
            {
                if ((long)Continue().Revision + 1 != next.Revision)
                    throw new IOException("저장이 변경되었습니다. 이어하기로 다시 읽어 주세요.");
                string temp = PathName + "." + Guid.NewGuid().ToString("N") + ".tmp";
                try
                {
                    using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                    {
                        new DataContractJsonSerializer(typeof(GameManager)).WriteObject(stream, next);
                        stream.Flush(true);
                    }
                    if (File.Exists(PathName)) File.Replace(temp, PathName, PathName + ".bak");
                    else File.Move(temp, PathName);
                }
                finally { if (File.Exists(temp)) File.Delete(temp); }
            }
        }
    }
}