using System;
using ZENN.Core;
using System.Collections.Generic;
using UnityEngine;

/*
    ProgressScore: decides which save wins when the phone and cloud differ.
    Compared in order: furthest checkpoints (summed over levels), skins owned, coins.
    A full tie keeps the phone's save.
*/
namespace ZENN.Systems
{
    public readonly struct ProgressScore
    {
        //=============================================================================================
        // Class Variables
        //=============================================================================================
        //---------------------------Constants-------------------------------
        private const int DefaultSkinCount = 1;

        //---------------------------Public API-------------------------------
        public readonly int SkinsOwned;
        public readonly int Coins;
        public readonly int Checkpoints;

        //=============================================================================================
        // Constructor
        //=============================================================================================
        public ProgressScore(int checkpoints, int skinsOwned, int coins)
        {
            Checkpoints = checkpoints;
            SkinsOwned = skinsOwned;
            Coins = coins;
        }

        //=============================================================================================
        // Custom Methods
        //=============================================================================================

        //---------------------------Building a Score-------------------------------
        public static ProgressScore From(IReadOnlyDictionary<string, string> save)
        {
            return new ProgressScore(CountCheckpoints(save), CountSkinsOwned(save), ReadCoins(save));
        }

        //---------------------------Comparing-------------------------------
        // Strictly higher: a tie is not higher
        public bool IsHigherThan(ProgressScore other)
        {
            if (Checkpoints != other.Checkpoints) return Checkpoints > other.Checkpoints;
            if (SkinsOwned != other.SkinsOwned) return SkinsOwned > other.SkinsOwned;
            return Coins > other.Coins;
        }

        public override string ToString()
        {
            return $"{Checkpoints} checkpoint(s), {SkinsOwned} skin(s), {Coins} coin(s)";
        }

        //---------------------------Reading the Save-------------------------------
        private static int ReadCoins(IReadOnlyDictionary<string, string> save)
        {
            // Same rule as WalletService: a missing, corrupt or negative value counts as 0
            if (save.TryGetValue(WalletService.CoinsKey, out string raw)
                && int.TryParse(raw, out int coins)
                && coins >= 0)
            {
                return coins;
            }

            return 0;
        }

        private static int CountSkinsOwned(IReadOnlyDictionary<string, string> save)
        {
            if (!save.TryGetValue(SkinService.StateKey, out string json))
            {
                return DefaultSkinCount;
            }

            try
            {
                var state = JsonUtility.FromJson<SkinService.SkinSaveData>(json);
                int owned = state?.ownedSkinIds?.Count ?? 0;
                return Math.Max(DefaultSkinCount, owned);
            }
            catch (ArgumentException)
            {
                // Unreadable skin state counts as having only the default skin
                return DefaultSkinCount;
            }
        }
        // Field name must match LevelSaveData
        [Serializable]
        private class LevelCheckpointData
        {
            public int furthestCheckpoint;
        }

        private static int CountCheckpoints(IReadOnlyDictionary<string, string> save)
        {
            int total = 0;

            foreach (KeyValuePair<string, string> pair in save)
            {
                if (!pair.Key.StartsWith(LevelProgressKeys.SaveKeyPrefix, StringComparison.Ordinal)) continue;

                try
                {
                    var level = JsonUtility.FromJson<LevelCheckpointData>(pair.Value);
                    total += Math.Max(0, level?.furthestCheckpoint ?? 0);
                }
                catch (ArgumentException)
                {
                    // An unreadable level counts as 0
                }
            }

            return total;
        }
    }
}
