/*
 * LevelSaveData: one level's saved progress (coins, positions, checkpoints).
 * - Plain data; LevelStateManager saves it as JSON.
 * - Renaming a field breaks existing saves. ProgressScore also reads furthestCheckpoint by name.
 */
using System;
using System.Text;
using System.Collections.Generic;
using UnityEngine;

namespace ZENN.Gameplay
{
    [Serializable]
    public class LevelSaveData
    {
        public string levelId;

        // Coins already picked up, so they stay collected after a reload
        public List<string> collectedCoinIds = new List<string>();

        // The has... flags are needed because a Vector3 can't be null and (0,0,0) is a valid position
        public bool hasLastPosition;
        public Vector3 lastPosition;

        public bool hasGroundedPosition;
        public Vector3 lastGroundedPosition;

        // Checkpoint numbers; 0 means none reached
        public int activeCheckpoint;   // where a fall respawns
        public int furthestCheckpoint; // highest ever reached
        public LevelSaveData()
        {
        }

        public LevelSaveData(string levelId)
        {
            this.levelId = levelId;
        }

        public bool IsCoinCollected(string coinId)
        {
            return !string.IsNullOrWhiteSpace(coinId) && collectedCoinIds.Contains(coinId);
        }

        public void MarkCoinCollected(string coinId)
        {
            if (string.IsNullOrWhiteSpace(coinId)) return;
            // No duplicates: collecting the same coin twice must not add it twice
            if (!collectedCoinIds.Contains(coinId))
            {
                collectedCoinIds.Add(coinId);
            }
        }

        public void RecordPosition(Vector3 position, bool isGrounded)
        {
            hasLastPosition = true;
            lastPosition = position;

            // Grounded positions are the safe respawn points
            if (isGrounded)
            {
                hasGroundedPosition = true;
                lastGroundedPosition = position;
            }
        }

        public bool TryGetRestorePosition(out Vector3 restorePosition)
        {
            // Grounded wins even if lastPosition is newer
            if (hasGroundedPosition)
            {
                restorePosition = lastGroundedPosition;
                return true;
            }

            // Fallback: the player was only ever recorded in the air
            if (hasLastPosition)
            {
                restorePosition = lastPosition;
                return true;
            }

            restorePosition = default;
            return false;
        }

        // Returns true if anything changed
        public bool SetCheckpoint(int number)
        {
            if (number <= 0 || (number == activeCheckpoint && number <= furthestCheckpoint))
                return false;

            activeCheckpoint = number;
            furthestCheckpoint = Mathf.Max(furthestCheckpoint, number);
            return true;
        }

        public void ResetForFreshRun()
        {
            collectedCoinIds.Clear();
            hasLastPosition = false;
            lastPosition = default;
            hasGroundedPosition = false;
            lastGroundedPosition = default;
            activeCheckpoint = 0;
            furthestCheckpoint = 0;
        }

        public string ToDebugString()
        {
            var sb = new StringBuilder();
            sb.Append($"[LevelSaveData] levelId='{levelId}', ");
            sb.Append($"coins({collectedCoinIds.Count})=[{string.Join(", ", collectedCoinIds)}]");
            sb.Append($", hasLastPos={hasLastPosition} ({lastPosition})");
            sb.Append($", hasGroundedPos={hasGroundedPosition} ({lastGroundedPosition})");
            return sb.ToString();
        }
    }
}