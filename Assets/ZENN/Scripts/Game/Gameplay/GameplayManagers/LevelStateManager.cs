/*
 * LevelStateManager: remembers one level's progress (collected coins, player position) and saves it
 * In practice: the player grabs 3 of 10 coins, then leaves the level. On coming back, the 3 coins are still marked collected and the ball starts on the last solid ground it stood on.
 * Used by: CoinPickup (checks and marks coins through Current)
 * Depends on: LevelSaveData, SphereBody, Services.Save and Services.Sync (Systems), SaveServiceExtensions (Core)
 * Notes:
 * - One per level scene, reached through LevelStateManager.Current. Current is null in a scene without one, so callers must check.
 * - Position is sampled into memory every sampleInterval seconds. It only reaches disk on SaveNow(), when the app is paused/backgrounded, when this object is destroyed (scene unload), or just before a cloud push starts (so the cloud copy never misses the latest level changes), and only if something changed (isDirty).
 * - Save key is "level_state_" + level id. The level id defaults to the scene name, so renaming a scene orphans its save unless levelId is set explicitly.
 * - ResetLevelForFreshRun clears the data but does not move the player. Nothing calls it yet; it is groundwork for replaying on a fresh save (planned multiple save slots).
 */
using UnityEngine;
using UnityEngine.SceneManagement;
using ZENN.Core;
using ZENN.Systems;

namespace ZENN.Gameplay
{
    public class LevelStateManager : MonoBehaviour
    {
        private const string SaveKeyPrefix = "level_state_";

        public static LevelStateManager Current { get; private set; }

        [Header("Level Identity")]
        [Tooltip("Leave empty to use the active scene name.")]
        [SerializeField] private string levelId;

        [Header("Scene References")]
        [SerializeField] private SphereBody player;

        [Header("Position Sampling")]
        [Tooltip("How often (seconds) to sample the player's position & grounded state in memory.")]
        [SerializeField] private float sampleInterval = 0.25f;

        // In-memory copy of this level's save
        private LevelSaveData currentData;
        private float sampleTimer;

        // True when memory has changes that are not on disk yet
        private bool isDirty;

        public string LevelId => string.IsNullOrWhiteSpace(levelId)
            ? SceneManager.GetActiveScene().name
            : levelId;

        private string SaveKey => $"{SaveKeyPrefix}{LevelId}";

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

            LoadLevelData();
        }

        private void Start()
        {
            // Start runs after every Awake, so the player is ready to be moved
            RestorePlayerPositionIfSaved();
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
            isDirty = true;
            LogDebugState($"Collected {coinId}");
        }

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

            isDirty = true;

            if (saveImmediately)
            {
                SaveNow();
            }
        }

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

        private void FlushBeforeCloudPush()
        {
            // The push is about to read the save: write pending level changes first so the cloud copy is complete
            if (isDirty)
            {
                SaveNow();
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

        private void OnDestroy()
        {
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