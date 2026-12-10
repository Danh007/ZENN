/*
 * ISaveService: key-value string storage contract
 * In practice: save a string under a key, close and reopen the app, and read the same string back.
 * Used by: SettingsService, WalletService, SkinService, LevelStateManager (via Services.Save)
 * Depends on: nothing
 * Notes:
 * - Strings only. To store whole objects use SaveObject / TryLoadObject (SaveServiceExtensions).
 * - Use HasKey to tell a missing key apart from an empty saved value.
 */
namespace ZENN.Core
{
    public interface ISaveService
    {
        // Returns fallback if the key was never saved
        string GetString(string key, string fallback = "");
        void SetString(string key, string value);
        bool HasKey(string key);
        void DeleteKey(string key);
    }
}