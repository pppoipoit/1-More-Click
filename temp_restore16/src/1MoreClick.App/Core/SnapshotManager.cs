using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;

namespace OneMoreClick.Core
{
    public static class SnapshotManager
    {
        private static readonly string SnapPath =
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "snapshot.json");

        public static bool HasSnapshot() => File.Exists(SnapPath);

        /// <summary>บันทึก snapshot ก่อน app แก้ (ถ้ายังไม่มี)</summary>
        public static void TakeIfNotExists(Dictionary<string, object> states)
        {
            if (HasSnapshot()) return;
            Save(states);
        }

        public static void Save(Dictionary<string, object> states)
        {
            File.WriteAllText(SnapPath, JsonConvert.SerializeObject(states, Formatting.Indented));
        }

        public static Dictionary<string, object> Restore()
        {
            if (!HasSnapshot()) return null;
            return JsonConvert.DeserializeObject<Dictionary<string, object>>(
                File.ReadAllText(SnapPath));
        }
    }
}