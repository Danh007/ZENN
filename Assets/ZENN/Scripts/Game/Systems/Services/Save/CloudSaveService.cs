using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using ZENN.Core;

/*
    CloudSaveService: the game's save. Every write lands on the phone first, instantly, online or not.
    Changed progress is sent to Unity Cloud Save at checkpoints. Bootstrap publishes this one object as both
    Services.Save (what the game writes to) and Services.Sync (the cloud side: pull and push).

    Conflict rule: when the phone and the cloud disagree, the save with more progress wins, as a whole.
    - Startup pull: the cloud save replaces the local one if its progress score is higher, or if the local data
      belongs to another player. Otherwise the local save stays.
    - Push: if the cloud already has a higher score, the push is held back and the cloud wins at the next
      startup. Otherwise the whole local save replaces the cloud copy.

    Terms
    - Snapshot: the whole synced save as a dictionary, game key -> the string the game saved under it.
    - Pending changes: the phone has changes the cloud has not received. One flag, saved on the phone, so it
      survives the app being killed.
    - Checkpoint: a moment worth a network call (app paused, scene changed, startup). Never every coin.
    - Pull / Push: pull = cloud to phone (once, at startup). Push = phone to cloud (at checkpoints).
    - Progress score: skins owned, then coins. See ProgressScore.
    - Owner: the player ID the local data belongs to. If it differs from the signed-in player (fresh install,
      or the player switched account), the local data is not theirs and the cloud save replaces it.
    - Local-only key: saved on the phone and never sent (like settings). Keys starting with "cloudsync." are
      this class's own bookkeeping and are also never sent.

    Limits: keys written before this class existed are not sent until saved again (PlayerPrefs cannot list its
    keys). A push has no timeout of its own; it relies on the UGS request timeout.
*/
namespace ZENN.Systems
{
    public class CloudSaveService : ISaveService, ICloudSyncService
    {
        //=============================================================================================
        // Class Variables
        //=============================================================================================
        //---------------------------Constants-------------------------------
        // Our own bookkeeping, stored beside the game's keys but never synced
        private const string ReservedPrefix = "cloudsync.";
        private const string OwnerKey = "cloudsync.owner";
        private const string PendingKey = "cloudsync.pending";

        // Same name the first version used, so existing installs keep their saved key list
        private const string SyncedKeysKey = "cloudsync.known";

        // JsonUtility cannot save a bare list, so the key list is wrapped in a class
        [Serializable]
        private class KeyList
        {
            public List<string> keys = new List<string>();
        }

        //---------------------------Dependencies-------------------------------
        private readonly ISaveService _local;
        private readonly IAccountService _account;
        private readonly int _pullTimeoutSeconds;
        private readonly HashSet<string> _localOnlyKeys = new HashSet<string>();

        //---------------------------Runtime State-------------------------------
        // Every synced key written through this class. PlayerPrefs cannot list its keys, so we keep the list.
        private readonly HashSet<string> _syncedKeys;

        private bool _hasPendingChanges;

        // Goes up on every change, so a push can tell whether anything changed while it was running
        private int _changeCount;

        private string _ownerId;
        private bool _isPushing;
        private bool _pushAgainRequested;

        //---------------------------Public API-------------------------------
        public event Action BeforePush;
        public bool HasPendingChanges => _hasPendingChanges;
        public string LastError { get; private set; } = string.Empty;

        //=============================================================================================
        // Constructor
        //=============================================================================================
        public CloudSaveService(
            ISaveService local,
            IAccountService account,
            IEnumerable<string> localOnlyKeys = null,
            int pullTimeoutSeconds = 10)
        {
            // Bootstrap always provides both; fail loudly if that ever changes
            _local = local ?? throw new ArgumentNullException(nameof(local));
            _account = account ?? throw new ArgumentNullException(nameof(account));
            _pullTimeoutSeconds = Math.Max(1, pullTimeoutSeconds);

            AddLocalOnlyKeys(localOnlyKeys);

            _syncedKeys = LoadSyncedKeys();
            _hasPendingChanges = _local.HasKey(PendingKey);
            _ownerId = _local.GetString(OwnerKey, string.Empty);
        }

        //=============================================================================================
        // Custom Methods
        //=============================================================================================

        //---------------------------ISaveService: local first, never the network-------------------------------
        public string GetString(string key, string fallback = "")
            => _local.GetString(key, fallback);

        public bool HasKey(string key)
            => _local.HasKey(key);

        public void SetString(string key, string value)
        {
            if (!IsLocalOnly(key))
            {
                // Same value again: nothing changed, so there is nothing to sync
                if (_local.HasKey(key) && _local.GetString(key) == value) return;

                // Marker first, value second: a kill in between costs one extra push, never a lost change
                MarkChanged(key, isDeleted: false);
            }

            _local.SetString(key, value);
        }

        public void DeleteKey(string key)
        {
            if (!IsLocalOnly(key))
            {
                if (!_local.HasKey(key)) return;
                MarkChanged(key, isDeleted: true);
            }

            _local.DeleteKey(key);
        }

        //---------------------------Pull: cloud to phone-------------------------------
        public async Task<bool> PullAsync()
        {
            if (!_account.IsSignedIn)
            {
                LastError = "Pull skipped: not signed in.";
                return false;
            }

            CloudResult cloud = await FetchWithTimeoutAsync();

            if (!cloud.Ok)
            {
                LastError = cloud.Error;
                Debug.LogWarning($"CloudSaveService: pull failed. {LastError}");
                return false;
            }

            ResolveAgainstCloud(cloud.Snapshot);
            RememberOwner();

            LastError = string.Empty;
            return true;
        }

        private async Task<CloudResult> FetchWithTimeoutAsync()
        {
            Task<CloudResult> fetch = CloudSaveClient.FetchAsync();

            // A late answer is dropped on purpose: a fetch only reads, so ignoring it changes nothing
            if (!await NetworkTimeout.FinishesInTimeAsync(fetch, _pullTimeoutSeconds))
            {
                return CloudResult.Failure($"Pull timed out after {_pullTimeoutSeconds}s.");
            }

            return await fetch;
        }

        // Decides which save wins and applies the decision to local storage
        private void ResolveAgainstCloud(Dictionary<string, string> cloud)
        {
            // This player has no cloud save yet: the local save stays and the next push creates it
            if (cloud == null)
            {
                Debug.Log("CloudSaveService: no cloud save yet for this player. Keeping the local save.");
                return;
            }

            // Local data that belongs to another player (fresh install, or an account switch) is not this player's progress
            if (!OwnsLocalData())
            {
                Debug.Log("CloudSaveService: first sync for this player. The cloud save wins.");
                ReplaceLocalWithCloud(cloud);
                return;
            }

            ProgressScore localScore = ProgressScore.From(BuildLocalSnapshot());
            ProgressScore cloudScore = ProgressScore.From(cloud);

            if (cloudScore.IsHigherThan(localScore))
            {
                Debug.Log($"CloudSaveService: the cloud save wins ({cloudScore} beats {localScore}).");
                ReplaceLocalWithCloud(cloud);
                return;
            }

            Debug.Log($"CloudSaveService: the local save stays ({localScore} vs cloud {cloudScore}).");

            // Local is ahead: make sure the cloud gets it
            if (localScore.IsHigherThan(cloudScore))
            {
                SetPending(true);
            }
        }

        // Makes the phone's synced keys exactly match the cloud save
        private void ReplaceLocalWithCloud(Dictionary<string, string> cloud)
        {
            foreach (KeyValuePair<string, string> pair in cloud)
            {
                if (IsLocalOnly(pair.Key)) continue;

                // Written straight to the local save: this is not a player change, so nothing is marked pending
                _local.SetString(pair.Key, pair.Value);
                _syncedKeys.Add(pair.Key);
            }

            // Keys the cloud save does not have belong to the save being replaced
            foreach (string key in new List<string>(_syncedKeys))
            {
                if (cloud.ContainsKey(key)) continue;

                _local.DeleteKey(key);
                _syncedKeys.Remove(key);
            }

            SaveSyncedKeys();
            SetPending(false);
        }

        //---------------------------Push: phone to cloud-------------------------------
        public async Task<bool> PushAsync()
        {
            if (_isPushing)
            {
                // Don't start a second request; the running push goes again when it finishes
                _pushAgainRequested = true;
                return !_hasPendingChanges;
            }

            _isPushing = true;

            try
            {
                bool ok;

                do
                {
                    _pushAgainRequested = false;
                    ok = await PushOnceAsync();
                }
                while (ok && _pushAgainRequested);

                return ok;
            }
            finally
            {
                _isPushing = false;
            }
        }

        private async Task<bool> PushOnceAsync()
        {
            // Lets anything holding unsaved state write it locally before we read it
            RaiseBeforePush();

            if (!_hasPendingChanges)
            {
                LastError = string.Empty;
                return true;
            }

            // Offline at startup? Try signing in again now; the network may be back
            if (!_account.IsSignedIn && !await _account.StartAsync())
            {
                LastError = "Push skipped: not signed in.";
                return false;
            }

            // A reinstalled phone that could not reach the cloud must not push its starter coins over the real balance
            if (!OwnsLocalData())
            {
                LastError = "Push blocked: this phone has not pulled this player's cloud save yet.";
                return false;
            }

            int changeCountAtStart = _changeCount;
            Dictionary<string, string> snapshot = BuildLocalSnapshot();

            CloudResult cloud = await CloudSaveClient.FetchAsync();

            if (!cloud.Ok)
            {
                LastError = cloud.Error;
                Debug.LogWarning($"CloudSaveService: push failed while reading the cloud. {LastError}");
                return false;
            }

            if (CloudHasMoreProgress(cloud, snapshot))
            {
                return false;
            }

            CloudResult saved = await CloudSaveClient.SaveAsync(snapshot);

            if (!saved.Ok)
            {
                // Everything stays pending and goes out at the next checkpoint
                LastError = saved.Error;
                Debug.LogWarning($"CloudSaveService: push failed. {LastError}");
                return false;
            }

            // Changed again while the request was running: stays pending for the next checkpoint
            if (_changeCount == changeCountAtStart)
            {
                SetPending(false);
            }

            LastError = string.Empty;
            Debug.Log($"CloudSaveService: push ok for player {_account.PlayerId} in '{_account.EnvironmentName}': sent {snapshot.Count} key(s).");
            return true;
        }

        // The conflict check at push time. Never overwrites a cloud save that is ahead.
        private bool CloudHasMoreProgress(CloudResult cloud, Dictionary<string, string> localSnapshot)
        {
            if (!cloud.HasSave) return false;

            ProgressScore cloudScore = ProgressScore.From(cloud.Snapshot);
            ProgressScore localScore = ProgressScore.From(localSnapshot);

            if (!cloudScore.IsHigherThan(localScore)) return false;

            LastError = $"Push held back: the cloud save ({cloudScore}) is ahead of this phone ({localScore}). The cloud save wins at the next startup.";
            Debug.LogWarning($"CloudSaveService: {LastError}");
            return true;
        }

        private void RaiseBeforePush()
        {
            Action handlers = BeforePush;
            if (handlers == null) return;

            // One failing handler must not stop the others or the push
            foreach (Delegate handler in handlers.GetInvocationList())
            {
                try
                {
                    ((Action)handler)();
                }
                catch (Exception e)
                {
                    Debug.LogException(e);
                }
            }
        }

        //---------------------------Snapshots and Ownership-------------------------------
        private Dictionary<string, string> BuildLocalSnapshot()
        {
            var snapshot = new Dictionary<string, string>();

            foreach (string key in _syncedKeys)
            {
                if (_local.HasKey(key))
                {
                    snapshot[key] = _local.GetString(key);
                }
            }

            return snapshot;
        }

        private bool OwnsLocalData()
        {
            return !string.IsNullOrEmpty(_ownerId) && _ownerId == _account.PlayerId;
        }

        // Remembers which player the local data belongs to
        private void RememberOwner()
        {
            string playerId = _account.PlayerId;
            if (string.IsNullOrEmpty(playerId) || playerId == _ownerId) return;

            _ownerId = playerId;
            _local.SetString(OwnerKey, playerId);
        }

        //---------------------------Bookkeeping-------------------------------
        private void MarkChanged(string key, bool isDeleted)
        {
            bool keyListChanged = isDeleted ? _syncedKeys.Remove(key) : _syncedKeys.Add(key);

            if (keyListChanged)
            {
                SaveSyncedKeys();
            }

            _changeCount++;
            SetPending(true);
        }

        private void SetPending(bool isPending)
        {
            if (_hasPendingChanges == isPending) return;

            _hasPendingChanges = isPending;

            if (isPending)
            {
                _local.SetString(PendingKey, "1");
            }
            else
            {
                _local.DeleteKey(PendingKey);
            }
        }

        private bool IsLocalOnly(string key)
        {
            return string.IsNullOrWhiteSpace(key)
                || key.StartsWith(ReservedPrefix, StringComparison.Ordinal)
                || _localOnlyKeys.Contains(key);
        }

        private void AddLocalOnlyKeys(IEnumerable<string> keys)
        {
            if (keys == null) return;

            foreach (string key in keys)
            {
                if (!string.IsNullOrWhiteSpace(key))
                {
                    _localOnlyKeys.Add(key);
                }
            }
        }

        private HashSet<string> LoadSyncedKeys()
        {
            var keys = new HashSet<string>();

            if (_local.TryLoadObject(SyncedKeysKey, out KeyList list) && list.keys != null)
            {
                foreach (string key in list.keys)
                {
                    // A key may have become local-only since it was saved in the list
                    if (!IsLocalOnly(key))
                    {
                        keys.Add(key);
                    }
                }
            }

            return keys;
        }

        // Written to the local save directly, so it never marks itself as a change
        private void SaveSyncedKeys()
        {
            _local.SaveObject(SyncedKeysKey, new KeyList { keys = new List<string>(_syncedKeys) });
        }
    }
}