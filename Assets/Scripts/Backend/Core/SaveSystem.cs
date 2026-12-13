using System;
using System.IO;
using UnityEngine;

namespace Incremental.Backend.Core
{
    public static class SaveSystem
    {
        private const string FileName = "amazorra_save.json";

        private static string FilePath => Path.Combine(Application.persistentDataPath, FileName);

        public static void Save(AmazorraSaveData data)
        {
            if (data == null) return;
            data.savedUnixMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            var json = JsonUtility.ToJson(data, prettyPrint: true);
            File.WriteAllText(FilePath, json);
        }

        public static bool TryLoad(out AmazorraSaveData data)
        {
            data = null;
            if (!File.Exists(FilePath)) return false;

            try
            {
                var json = File.ReadAllText(FilePath);
                data = JsonUtility.FromJson<AmazorraSaveData>(json);
                return data != null;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"No se pudo cargar el guardado Amazorra: {e.Message}");
                return false;
            }
        }

        public static void Delete()
        {
            if (File.Exists(FilePath)) File.Delete(FilePath);
        }
    }
}
