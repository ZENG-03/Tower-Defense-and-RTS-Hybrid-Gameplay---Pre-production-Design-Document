using UnityEngine;
using System.Collections.Generic;

namespace TD_RTS.Core
{
    [CreateAssetMenu(menuName = "TD_RTS/Localization", fileName = "LocalizationSO")]
    public class LocalizationSO : ScriptableObject
    {
        public string language = "en";

        [System.Serializable]
        public struct Entry { public string key; public string value; }

        public Entry[] entries;

        private Dictionary<string, string> cache;

        public void BuildCache()
        {
            cache = new Dictionary<string, string>();
            if (entries == null) return;
            foreach (var e in entries)
            {
                if (!cache.ContainsKey(e.key)) cache[e.key] = e.value;
            }
        }

        public string Get(string key)
        {
            if (cache == null) BuildCache();
            if (cache != null && cache.TryGetValue(key, out var v)) return v;
            return key; // 回退为 key 本身（未找到翻译时返回原始键以便调试）
        }
    }
}
