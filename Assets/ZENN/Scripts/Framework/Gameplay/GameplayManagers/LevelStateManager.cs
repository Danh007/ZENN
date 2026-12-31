/*
 * LevelStateManager: owns one level's progress and player respawning, and reports the visit to analytics.
 * - One per level scene. LevelStateManager.Current is null elsewhere.
 * - Loading a level puts the player on their last grounded position. Falling into a KillZone puts them on the active checkpoint, or the level start if none.
 * - Saves on a checkpoint change, coin pickup, level reset, focus lost, app pause, scene unload and before a cloud push.
 * - Stores how many coins are left, for the reminder text.
 * - Raises LevelWon the first time the highest checkpoint is reached.
 * - The save key uses the scene name unless levelId is set, so renaming a scene orphans its save.
 * - level_ended and coin_collected are sent on unload, so they are lost if the OS kills the app.
 */
using UnityEngine;
using UnityEngine.SceneManagement;
using ZENN.Core;
using ZENN.Systems;
using System;
using System.Collections.Generic;

namespace ZENN.Gameplay
{
    public class LevelStateManager : MonoBehaviour
    {

        //---------------------------Public API-------------------------------
        public static LevelStateManager Current { get; private set; }

        public string LevelId => string.IsNullOrWhiteSpace(levelId)
            ? SceneManager.GetActiveScene().name
            : levelId;

        //---------------------------Inspector Configuration------------------------------
        [Header("Level Identity")]
        [Tooltip("Leave empty to use the active scene name.")]
        [SerializeField] private string levelId;

        [Header("Scene References")]
        [SerializeField] private SphereBody player;

        [Header("Position Sampling")]
        [Tooltip("How often (seconds) to sample the player's position & grounded state in memory.")]
        [SerializeField] private float sampleInterval = 0.25f;

        //---------------------------Runtime State-------------------------------
        // In-memory copy of this level's save
        private LevelSaveData currentData;
        private float sampleTimer;

        // True when memory has changes that are not on disk yet
        private bool isDirty;

        // Analytics for this visit: when it began, and the coins paid out since then
        private float levelStartTime;
        private bool levelStartRecorded;
        private int coinsEarnedThisVisit;

        // Sends the direction the player should face
        public event Action<Vector3> PlayerRespawned;

        // Raised once, on the first time the highest checkpoint is reached
        public event Action LevelWon;

        // 0 to 100, based on the furthest checkpoint
        public float ProgressPercent => highestCheckpoint == 0 || currentData == null
            ? 0f
            : Mathf.Clamp01((float)currentData.furthestCheckpoint / highestCheckpoint) * 100f;

        private readonly Dictionary<int, Checkpoint> checkpoints = new Dictionary<int, Checkpoint>();
        private int highestCheckpoint;

        // Coins placed in this level
        private int totalCoins;
        private Vector3 startPosition;
        private Vector3 startForward;
        //---------------------------Helpers-------------------------------
        private string SaveKey => $"{LevelProgressKeys.SaveKeyPrefix}{LevelId}";

        private ISaveService Save => Services.Save;


        private void Awake()
        {
            if (Current != null && Current != this)
            {
                Debug.LogWarning($"Duplicate LevelStateManager in scene '{SceneManager.GetActiveScene().name}'. Replacing reference.", this);
            }
            Current = this;

            // Lets a cloud push ask this level to write its unsaved changes first
            if (Services.Sync != null)
            {
                Services.Sync.BeforePush += FlushBeforeCloudPush;
            }

            if (player == null)
            {
                player = FindAnyObjectByType<SphereBody>();
            }
            FindCheckpoints();
            LoadLevelData();

            // Counted in Awake: collected coins remove themselves in Start
            totalCoins = FindObjectsByType<CoinPickup>().Length;
            SaveCoinsLeft();
        }

        private void Start()
        {
            
            if (player != null)
            {
                startPosition = player.transform.position;
                startForward = player.transform.forward;
            }
            // Start runs after every Awake, so the player is ready to be moved
            RestorePlayerPositionIfSaved();
            ReportLevelStarted();
        }

        private void Update()
        {
            if (player == null || currentData == null) return;

            // Sampling only touches memory; disk writes happen in SaveNow / OnDestroy
            sampleTimer += Time.deltaTime;
            if (sampleTimer >= sampleInterval)
            {
                sampleTimer = 0f;
                SamplePlayerState();
            }
        }

        private void OnApplicationPause(bool paused)
        {
            // Mobile: the app can be killed while in the background, without OnDestroy running
            if (paused && isDirty)
            {
                SaveNow();
            }
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            // The shade or a dialog takes focus without pausing the app
            if (!hasFocus && isDirty)
            {
                SaveNow();
            }
        }

        private void OnDestroy()
        {
            // The level is unloading: report the visit first, then save and clean up
            ReportLevelEnded();

            // Saves when the level unloads. Not called if the app is killed; OnApplicationPause covers that.
            if (isDirty)
            {
                SaveNow();
            }

            if (Services.Sync != null)
            {
                Services.Sync.BeforePush -= FlushBeforeCloudPush;
            }

            if (Current == this)
            {
                Current = null;
            }
        }

        //=============================================================================================
        // Custom Methods
        //=============================================================================================

        //---------------------------Coins-------------------------------
        public bool IsCoinCollected(string coinId)
        {
            return currentData != null && currentData.IsCoinCollected(coinId);
        }

        public void MarkCoinCollected(string coinId)
        {
            if (currentData == null || string.IsNullOrWhiteSpace(coinId)) return;
            // Already collected: nothing changed, so don't mark dirty
            if (currentData.IsCoinCollected(coinId)) return;

            currentData.MarkCoinCollected(coinId);
            SaveCoinsLeft();
            isDirty = true;
            SaveNow(); // the wallet has already saved, so keep the level in step
            LogDebugState($"Collected {coinId}");
        }

        // Only adds to a counter in memory. The total goes to analytics once, when the level ends.
        public void RecordCoinsEarned(int amount)
        {
            if (amount > 0)
            {
                coinsEarnedThisVisit += amount;
            }
        }

        // Read by the win screen and the reminder, which may run outside this level
        private void SaveCoinsLeft()
        {
            int left = Mathf.Max(0, totalCoins - currentData.collectedCoinIds.Count);
            Save?.SetString(LevelProgressKeys.CoinsLeftKey, left.ToString());
        }

        //---------------------------Analytics-------------------------------
        private void ReportLevelStarted()
        {
            levelStartTime = Time.time;
            levelStartRecorded = true;
            Services.Analytics?.LevelStarted(LevelId);
        }

        private void ReportLevelEnded()
        {
            // Never report an end for a visit that was not reported as started
            if (!levelStartRecorded) return;
            levelStartRecorded = false;

            IAnalyticsService analytics = Services.Analytics;
            if (analytics == null) return;

            // One event for the coins of the whole visit, none if nothing was earned
            if (coinsEarnedThisVisit > 0)
            {
                analytics.CoinCollected(LevelId, coinsEarnedThisVisit);
            }

            analytics.LevelEnded(LevelId, Mathf.RoundToInt(Time.time - levelStartTime));
        }

        //---------------------------Saving-------------------------------
        public void SaveNow()
        {
            if (currentData == null) return;

            // Capture the latest position before writing
            SamplePlayerState();

            if (Save == null)
            {
                Debug.LogWarning("[LevelStateManager] Services.Save is null; skipping save.", this);
                return;
            }

            LogDebugState("Before SaveNow");
            Save.SaveObject(SaveKey, currentData);
            isDirty = false;
        }

        public void ResetLevelForFreshRun(bool saveImmediately = true)
        {
            if (currentData == null)
            {
                currentData = new LevelSaveData(LevelId);
            }
            else
            {
                currentData.ResetForFreshRun();
            }

            SaveCoinsLeft();
            isDirty = true;

            if (saveImmediately)
            {
                SaveNow();
            }
        }

        private void FlushBeforeCloudPush()
        {
            // The push is about to read the save: write pending level changes first so the cloud copy is complete
            if (isDirty)
            {
                SaveNow();
            }
        }

        //---------------------------Loading-------------------------------
        private void LoadLevelData()
        {
            // Start fresh; replaced below only if a valid save exists
            currentData = new LevelSaveData(LevelId);

            if (Save == null)
            {
                Debug.LogWarning("[LevelStateManager] Services.Save is null on load; starting with fresh in-memory level data.", this);
                return;
            }

            if (Save.TryLoadObject(SaveKey, out LevelSaveData loaded))
            {
                currentData = loaded;

                // Guard against a save written without an id
                if (string.IsNullOrWhiteSpace(currentData.levelId))
                {
                    currentData.levelId = LevelId;
                }
            }

            LogDebugState("After LoadLevelData");
        }

        private void RestorePlayerPositionIfSaved()
        {
            if (player == null || currentData == null) return;

            if (currentData.TryGetRestorePosition(out Vector3 restorePos))
            {
                player.TeleportTo(restorePos);
            }
        }

        //---------------------------Position Sampling-------------------------------
        private void SamplePlayerState()
        {
            if (player == null || currentData == null) return;

            Vector3 pos = player.transform.position;
            bool grounded = player.IsGrounded;

            // 0.0001 is a squared distance: movement under 0.01 units counts as standing still
            bool positionChanged = !currentData.hasLastPosition ||
                                   (currentData.lastPosition - pos).sqrMagnitude > 0.0001f;
            bool groundedChanged = grounded && (!currentData.hasGroundedPosition ||
                                                (currentData.lastGroundedPosition - pos).sqrMagnitude > 0.0001f);

            currentData.RecordPosition(pos, grounded);

            if (positionChanged || groundedChanged)
            {
                isDirty = true;
            }
        }

        //---------------------------Checkpoints-------------------------------
        private void FindCheckpoints()
        {
            foreach (Checkpoint checkpoint in FindObjectsByType<Checkpoint>())
            {
                if (!checkpoints.TryAdd(checkpoint.Number, checkpoint))
                    Debug.LogWarning($"Duplicate checkpoint number {checkpoint.Number}.", checkpoint);

                highestCheckpoint = Mathf.Max(highestCheckpoint, checkpoint.Number);
            }
        }

        public void SetCheckpoint(int number)
        {
            if (currentData == null) return;

            // Checked before SetCheckpoint changes the value
            bool firstWin = number == highestCheckpoint && currentData.furthestCheckpoint < highestCheckpoint;
            if (!currentData.SetCheckpoint(number)) return;

            isDirty = true;
            SaveNow();

            Services.Haptics?.Play(firstWin ? Haptic.Win : Haptic.Collect);
            if (firstWin) LevelWon?.Invoke();
        }

        public void RespawnPlayer()
        {
            if (player == null || currentData == null) return;

            Vector3 position = startPosition;
            Vector3 forward = startForward;

            if (checkpoints.TryGetValue(currentData.activeCheckpoint, out Checkpoint checkpoint))
            {
                position = checkpoint.SpawnPoint.position;
                forward = checkpoint.SpawnPoint.forward;
            }

            player.TeleportTo(position);

            // Replaces the ledge they fell from as the saved position
            currentData.RecordPosition(position, true);
            sampleTimer = 0f;
            isDirty = true;

            PlayerRespawned?.Invoke(forward);
        }

        //---------------------------Debugging-------------------------------
        private void LogDebugState(string context = "")
        {
            string prefix = string.IsNullOrWhiteSpace(context) ? "[LevelStateManager]" : $"[LevelStateManager | {context}]";
            if (currentData == null)
            {
                Debug.Log($"{prefix} currentData is NULL (isDirty={isDirty})", this);
                return;
            }

            Debug.Log($"{prefix} isDirty={isDirty} | {currentData.ToDebugString()}", this);
        }
    }
}