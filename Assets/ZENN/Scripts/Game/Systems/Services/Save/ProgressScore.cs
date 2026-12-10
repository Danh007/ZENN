using System;
using System.Collections.Generic;
using UnityEngine;

/*
    ProgressScore: the number that decides which save wins when the phone and the cloud disagree.
    More skins owned wins. If the skin counts are equal, more coins wins. If both are equal, neither is
    higher, and the save already on the phone stays.
    When levels and checkpoints exist, they become a new first tier in IsHigherThan; nothing else changes.

    Terms
    - Save (the parameter of From): a snapshot, the whole save as a dictionary of game key -> saved string.
    - Tier: one number in the comparison. A higher tier always beats a lower one, however big the lower one is.
    - Default skin: always owned, even when no skin state is saved yet, so a save with no skin key counts as 1 skin.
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

        //=============================================================================================
        // Constructor
        //=============================================================================================
        public ProgressScore(int skinsOwned, int coins)
        {
            SkinsOwned = skinsOwned;
            Coins = coins;
        }

        //=============================================================================================
        // Custom Methods
        //=============================================================================================

        //---------------------------Building a Score-------------------------------
        public static ProgressScore From(IReadOnlyDictionary<string, string> save)
        {
            return new ProgressScore(CountSkinsOwned(save), ReadCoins(save));
        }

        //---------------------------Comparing-------------------------------
        // Strictly higher: a tie is not higher
        public bool IsHigherThan(ProgressScore other)
        {
            if (SkinsOwned != other.SkinsOwned)
            {
                return SkinsOwned > other.SkinsOwned;
            }

            return Coins > other.Coins;
        }

        public override string ToString()
        {
            return $"{SkinsOwned} skin(s), {Coins} coin(s)";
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
    }
}
