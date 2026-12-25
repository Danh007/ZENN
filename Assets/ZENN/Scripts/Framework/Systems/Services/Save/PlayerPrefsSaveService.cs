/*
 * PlayerPrefsSaveService: ISaveService backed by Unity's PlayerPrefs
 * In practice: a value saved here is still there the next time the game starts. On Windows it is stored in the registry, not in the project folder, so deleting the project does not clear it.
 * Used by: Bootstrap (creates it and hands it to CloudSaveService, which is what the rest of the game sees as Services.Save)
 * Depends on: ISaveService (Core), UnityEngine.PlayerPrefs
 * Notes:
 * - The only class that knows local storage is PlayerPrefs. It knows nothing about the cloud: CloudSaveService wraps it and tracks what needs syncing.
 * - Saves to disk on every SetString and DeleteKey, so data survives the app being killed. Each call is a disk write, so avoid calling it every frame.
 * - Stateless, so there is nothing to Load (not ILoadable).
 * - Not encrypted. Values can be edited on the device.
 * - PlayerPrefs also holds Unity's sign-in token, so never call PlayerPrefs.DeleteAll(): it would sign the player out and make them a brand-new player.
 */
using UnityEngine;
using ZENN.Core;

namespace ZENN.Systems
{
    public class PlayerPrefsSaveService : ISaveService
    {
        public string GetString(string key, string fallback = "")
            => PlayerPrefs.GetString(key, fallback);

        public void SetString(string key, string value)
        {
            PlayerPrefs.SetString(key, value);
            // Flush now: on mobile the app can be killed without a quit callback
            PlayerPrefs.Save();
        }

        public bool HasKey(string key)
            => PlayerPrefs.HasKey(key);

        public void DeleteKey(string key)
        {
            PlayerPrefs.DeleteKey(key);
            PlayerPrefs.Save();
        }
    }
}