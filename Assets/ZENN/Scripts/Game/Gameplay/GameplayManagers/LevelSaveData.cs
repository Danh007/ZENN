/*
 * LevelSaveData: saved progress for one level (collected coins and last known positions)
 * In practice: the player grabs 3 of 10 coins, then leaves the level. On coming back, those 3 stay collected and the ball is placed on the last solid ground it stood on.
 * Used by: LevelStateManager (the only user)
 * Depends on: UnityEngine (Vector3)
 * Notes:
 * - Plain data with helper methods. It does not save itself; LevelStateManager stores it through ISaveService as JSON.
 * - Fields are public because Unity's serializer reads fields, not properties. Renaming a field breaks existing saves.
 * - Two positions are kept: the latest, and the latest while grounded. Restoring prefers the grounded one so the player doesn't respawn mid-air.
 * - ResetForFreshRun clears progress but keeps levelId.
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

        // Kept on purpose: the serializer needs a parameterless constructor,
        // and defining the one below would otherwise remove the implicit one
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

        public void ResetForFreshRun()
        {
            collectedCoinIds.Clear();
            hasLastPosition = false;
            lastPosition = default;
            hasGroundedPosition = false;
            lastGroundedPosition = default;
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