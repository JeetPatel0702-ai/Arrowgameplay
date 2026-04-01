using System;
using UnityEngine;

namespace ArrowEscape.Utils
{
    /// <summary>
    /// Helper for JSON serialization/deserialization since Unity's JsonUtility
    /// doesn't natively support top-level arrays.
    /// </summary>
    public static class JsonHelper
    {
        /// <summary>
        /// Deserializes a JSON array string (e.g., "[{...}, {...}]")
        /// into a C# array of type T.
        /// </summary>
        public static T[] FromJsonArray<T>(string json)
        {
            string wrapped = "{\"items\":" + json + "}";
            Wrapper<T> wrapper = JsonUtility.FromJson<Wrapper<T>>(wrapped);
            return wrapper.items;
        }

        /// <summary>
        /// Serializes an array to a JSON array string.
        /// </summary>
        public static string ToJsonArray<T>(T[] array, bool prettyPrint = false)
        {
            Wrapper<T> wrapper = new Wrapper<T> { items = array };
            string json = JsonUtility.ToJson(wrapper, prettyPrint);
            // Strip the wrapper: remove {"items": and trailing }
            int start = json.IndexOf('[');
            int end = json.LastIndexOf(']');
            return json.Substring(start, end - start + 1);
        }

        /// <summary>
        /// Loads a level from a JSON TextAsset.
        /// </summary>
        public static Data.LevelData LoadLevel(string json)
        {
            return JsonUtility.FromJson<Data.LevelData>(json);
        }

        /// <summary>
        /// Loads a level pack (array of levels) from JSON.
        /// </summary>
        public static Data.LevelPack LoadLevelPack(string json)
        {
            return JsonUtility.FromJson<Data.LevelPack>(json);
        }

        /// <summary>
        /// Serializes player data to JSON.
        /// </summary>
        public static string SerializePlayerData(Data.PlayerData data)
        {
            return JsonUtility.ToJson(data, false);
        }

        /// <summary>
        /// Deserializes player data from JSON.
        /// </summary>
        public static Data.PlayerData DeserializePlayerData(string json)
        {
            return JsonUtility.FromJson<Data.PlayerData>(json);
        }

        [Serializable]
        private class Wrapper<T>
        {
            public T[] items;
        }
    }
}
