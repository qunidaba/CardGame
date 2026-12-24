using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using Roguelike.Data;

namespace Roguelike
{
    /// <summary>
    /// 用户数据统一存储：Saves/userdata.json（字符串键值对），替代 PlayerPrefs。
    /// 局内存档仍在 Saves/run_save.json。首次使用会把旧 PlayerPrefs 里的用户数据迁移过来。
    /// </summary>
    public static class SavesStore
    {
        private static Dictionary<string, string> data;

        private static string FilePath => Path.Combine(RunSaveSystem.SaveDir, "userdata.json");

        private static void EnsureLoaded()
        {
            if (data != null) return;
            data = new Dictionary<string, string>();
            try
            {
                if (File.Exists(FilePath))
                {
                    var obj = MiniJson.Deserialize(File.ReadAllText(FilePath, Encoding.UTF8)) as Dictionary<string, object>;
                    if (obj != null)
                        foreach (var kv in obj)
                            data[kv.Key] = kv.Value != null ? kv.Value.ToString() : "";
                }
            }
            catch { }
        }

        public static bool Has(string key)
        {
            EnsureLoaded();
            return data.ContainsKey(key);
        }

        public static string GetString(string key, string def = "")
        {
            EnsureLoaded();
            return data.TryGetValue(key, out var v) ? v : def;
        }

        public static void SetString(string key, string value)
        {
            if (string.IsNullOrEmpty(key)) return;
            EnsureLoaded();
            data[key] = value ?? "";
        }

        public static int GetInt(string key, int def = 0)
        {
            EnsureLoaded();
            return data.TryGetValue(key, out var v) &&
                   int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out var n) ? n : def;
        }

        public static void SetInt(string key, int value) => SetString(key, value.ToString(CultureInfo.InvariantCulture));

        public static float GetFloat(string key, float def = 0f)
        {
            EnsureLoaded();
            return data.TryGetValue(key, out var v) &&
                   float.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out var n) ? n : def;
        }

        public static void SetFloat(string key, float value) => SetString(key, value.ToString("R", CultureInfo.InvariantCulture));

        public static void DeleteKey(string key)
        {
            EnsureLoaded();
            data.Remove(key);
        }

        /// <summary>写入磁盘</summary>
        public static void Save() => TrySave();

        public static bool TrySave()
        {
            EnsureLoaded();
            try
            {
                var dir = RunSaveSystem.SaveDir;
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                var outObj = new Dictionary<string, object>();
                foreach (var kv in data) outObj[kv.Key] = kv.Value;
                var temp = FilePath + ".tmp";
                File.WriteAllText(temp, MiniJson.Serialize(outObj), new UTF8Encoding(false));
                if (File.Exists(FilePath)) File.Replace(temp, FilePath, null);
                else File.Move(temp, FilePath);
                return true;
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[SavesStore] 保存失败: " + e.Message);
                data = null;
                return false;
            }
        }
    }
}
