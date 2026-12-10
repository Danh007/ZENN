/*
 * SaveServiceExtensions: save and load whole objects as JSON through any ISaveService
 * In practice: SaveObject(key, myData) stores a whole object as one string; TryLoadObject(key, out myData) brings it back, or returns false if nothing usable is saved.
 * Used by: LevelStateManager
 * Depends on: ISaveService, UnityEngine.JsonUtility
 * Notes:
 * - Extension methods, so every ISaveService implementation gets them without extra code.
 * - JsonUtility only handles [Serializable] classes and structs with public or [SerializeField] fields. Renaming a field breaks existing saves.
 * - TryLoadObject returns false for a missing key or unreadable JSON; it never throws.
 */
using UnityEngine;

namespace ZENN.Core
{
    public static class SaveServiceExtensions
    {
        public static void SaveObject<T>(this ISaveService save, string key, T value)
        {
            save.SetString(key, JsonUtility.ToJson(value));
        }

        public static bool TryLoadObject<T>(this ISaveService save, string key, out T value)
        {
            value = default;

            if (!save.HasKey(key)) return false;

            try
            {
                value = JsonUtility.FromJson<T>(save.GetString(key));
                return value != null;
            }
            catch (System.ArgumentException)
            {
                // Corrupt or incompatible JSON: report "no save" instead of crashing
                Debug.LogWarning($"SaveService: could not read '{key}' as {typeof(T).Name}");
                return false;
            }
        }
    }
}