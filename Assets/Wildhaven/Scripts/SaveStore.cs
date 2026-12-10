using System;
using System.IO;
using UnityEngine;

namespace Wildhaven
{
    public sealed class SaveStore
    {
        readonly string path;
        bool canWrite=true;
        public string Warning { get; private set; }
        public SaveStore(string directory) { path = Path.Combine(directory, "wildhaven-v1.json"); }
        public SaveData Load()
        {
            Warning = null;
            if (!File.Exists(path)) return new SaveData();
            try { return Read(path); }
            catch (Exception error)
            {
                // Keep the damaged file for recovery; never silently overwrite it.
                try { File.Copy(path, path + ".corrupt-" + DateTime.UtcNow.Ticks, false); }
                catch (Exception) { canWrite=false; }
                Warning = "Save damaged; recovered backup or started a new journey. " + error.Message;
                try { return Read(path + ".bak"); } catch { return new SaveData(); }
            }
        }
        static SaveData Read(string file)
        {
            var data = JsonUtility.FromJson<SaveData>(File.ReadAllText(file));
            if (data == null || data.version != 1) throw new InvalidDataException("Unsupported save format");
            return data;
        }
        public bool Save(SaveData data)
        {
            if(!canWrite)return false; // Preserve an unreadable save if no recovery copy could be made.
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                string temp = path + ".tmp";
                File.WriteAllText(temp, JsonUtility.ToJson(data, true));
                if (File.Exists(path)) File.Copy(path, path + ".bak", true);
                // Rename only after a complete write. A backup survives interrupted replacement.
                if (File.Exists(path)) File.Delete(path);
                File.Move(temp, path);
                return true;
            }
            catch (Exception error) { Warning = "Could not save progress: " + error.Message; return false; }
        }
    }
}
