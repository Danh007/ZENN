using System;
using System.Collections.Generic;
using System.Threading.Tasks;
// Our own class is also called CloudSaveService, so the package's one gets an alias
using UgsCloudSave = Unity.Services.CloudSave.CloudSaveService;

/*
    CloudSaveClient: the only file that talks to the Unity Cloud Save package.
    The whole save is stored as ONE cloud key called "progress", holding a list of key/value entries.
    This file turns that list into a plain dictionary on the way in, and back into a list on the way out,
    so the rest of the game never sees the package. Neither call throws: a failure comes back as Ok = false.

    Terms
    - Snapshot: the whole save as a plain dictionary, game key -> the string the game saved under it.
      A snapshot of null means "this player has no cloud save yet".
    - Entry: one game key and its value, as stored inside the cloud "progress" object.
*/
namespace ZENN.Systems
{
    // What every cloud call hands back
    public readonly struct CloudResult
    {
        //=============================================================================================
        // Class Variables
        //=============================================================================================
        //---------------------------Public API-------------------------------
        public readonly bool Ok;
        public readonly string Error;

        // Only set by a successful fetch of a player who already has a cloud save
        public readonly Dictionary<string, string> Snapshot;

        public bool HasSave => Snapshot != null;

        //=============================================================================================
        // Constructor
        //=============================================================================================
        private CloudResult(bool ok, string error, Dictionary<string, string> snapshot)
        {
            Ok = ok;
            Error = error;
            Snapshot = snapshot;
        }

        //=============================================================================================
        // Custom Methods
        //=============================================================================================

        //---------------------------Creating Results-------------------------------
        public static CloudResult Success(Dictionary<string, string> snapshot = null)
            => new CloudResult(true, string.Empty, snapshot);

        public static CloudResult Failure(string error)
            => new CloudResult(false, error, null);
    }

    public static class CloudSaveClient
    {
        //=============================================================================================
        // Class Variables
        //=============================================================================================
        //---------------------------Constants-------------------------------
        // The one cloud key that holds the whole save
        private const string CloudKey = "progress";

        //---------------------------Cloud Data Shape-------------------------------
        // What is stored in the cloud under CloudKey. Public fields, because the package reads and writes them as JSON.
        [Serializable]
        public class CloudProgress
        {
            // Written for future save migrations; nothing reads it yet
            public int version = 1;
            public string savedAt;
            public List<CloudEntry> entries = new List<CloudEntry>();
        }

        [Serializable]
        public class CloudEntry
        {
            public string key;
            public string value;
        }

        //=============================================================================================
        // Custom Methods
        //=============================================================================================

        //---------------------------Reading-------------------------------
        // Reads the player's cloud save. A player who never saved comes back as Ok with no snapshot.
        public static async Task<CloudResult> FetchAsync()
        {
            try
            {
                var items = await UgsCloudSave.Instance.Data.Player.LoadAsync(new HashSet<string> { CloudKey });

                // A key that was never saved is simply missing: a new player
                if (!items.TryGetValue(CloudKey, out var item))
                {
                    return CloudResult.Success();
                }

                return CloudResult.Success(ToSnapshot(item.Value.GetAs<CloudProgress>()));
            }
            catch (Exception e)
            {
                return CloudResult.Failure(Describe(e));
            }
        }

        //---------------------------Writing-------------------------------
        // Replaces the player's cloud save with this snapshot
        public static async Task<CloudResult> SaveAsync(Dictionary<string, string> snapshot)
        {
            try
            {
                var data = new Dictionary<string, object> { { CloudKey, ToProgress(snapshot) } };
                await UgsCloudSave.Instance.Data.Player.SaveAsync(data);
                return CloudResult.Success();
            }
            catch (Exception e)
            {
                return CloudResult.Failure(Describe(e));
            }
        }

        //---------------------------Converting-------------------------------
        // Null when there is nothing usable in the cloud object
        private static Dictionary<string, string> ToSnapshot(CloudProgress progress)
        {
            if (progress == null || progress.entries == null)
            {
                return null;
            }

            var snapshot = new Dictionary<string, string>();

            foreach (CloudEntry entry in progress.entries)
            {
                if (entry == null || string.IsNullOrWhiteSpace(entry.key))
                {
                    continue;
                }

                snapshot[entry.key] = entry.value ?? string.Empty;
            }

            return snapshot.Count > 0 ? snapshot : null;
        }

        private static CloudProgress ToProgress(Dictionary<string, string> snapshot)
        {
            var progress = new CloudProgress { savedAt = DateTime.UtcNow.ToString("o") };

            foreach (KeyValuePair<string, string> pair in snapshot)
            {
                progress.entries.Add(new CloudEntry { key = pair.Key, value = pair.Value });
            }

            return progress;
        }

        private static string Describe(Exception e)
        {
            return $"{e.GetType().Name}: {e.Message}";
        }
    }
}
