using System;
using System.IO;
using UnityEngine;

namespace Wildhaven
{
    /// <summary>
    /// Reads and writes the save file. Writes go through a temp file and keep a backup, and a
    /// damaged save is copied aside rather than overwritten, so progress is never silently lost.
    /// </summary>
    public sealed class SaveStore
    {
        // The island replaced the first world, so its saves live in a new file and the old one is left alone.
        const string FileName="wildhaven-island.json",BackupSuffix=".bak",TempSuffix=".tmp",CorruptSuffix=".corrupt-";

        readonly string path;
        bool canWrite=true;

        /// <summary>Why the last load or save went wrong, or null.</summary>
        public string Warning {get;private set;}

        public SaveStore(string directory)
        {
            path=Path.Combine(directory,FileName);
        }

        public SaveData Load()
        {
            Warning=null;
            if(!File.Exists(path))return new SaveData();
            try
            {
                return Read(path);
            }
            catch(Exception error)
            {
                Warning="Save damaged; recovered backup or started a new journey. "+error.Message;
                PreserveDamagedFile();
                try{return Read(path+BackupSuffix);}
                catch(Exception){return new SaveData();}
            }
        }

        public bool Save(SaveData data)
        {
            // Never overwrite an unreadable save that could not be copied aside.
            if(!canWrite)return false;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                string temp=path+TempSuffix;
                File.WriteAllText(temp,JsonUtility.ToJson(data,true));
                // Swap files only after a complete write; the backup survives an interrupted swap.
                if(File.Exists(path))
                {
                    File.Copy(path,path+BackupSuffix,true);
                    File.Delete(path);
                }
                File.Move(temp,path);
                return true;
            }
            catch(Exception error)
            {
                Warning="Could not save progress: "+error.Message;
                return false;
            }
        }

        void PreserveDamagedFile()
        {
            try{File.Copy(path,path+CorruptSuffix+DateTime.UtcNow.Ticks,false);}
            catch(Exception){canWrite=false;}
        }

        static SaveData Read(string file)
        {
            string text=File.ReadAllText(file);
            var header=JsonUtility.FromJson<SaveHeader>(text);
            if(header==null)throw new InvalidDataException("Empty save");
            // Saves from before free building are carried over rather than refused.
            if(header.version==SaveDataV1.Version)return SaveMigration.FromV1(JsonUtility.FromJson<SaveDataV1>(text));
            // The second format differs from the current one only in what has been added since.
            if(header.version==SaveMigration.Version2)return SaveMigration.FromV2(JsonUtility.FromJson<SaveData>(text));
            if(header.version!=SaveData.CurrentVersion)throw new InvalidDataException("Unsupported save format");
            return JsonUtility.FromJson<SaveData>(text);
        }
    }
}
