/*
 * ScriptableObjectConfigService: IConfigService that answers only from the assets in the project
 * In practice: Bootstrap hands it the Economy Config asset assigned in the Inspector; every value comes from that asset or from the skin's catalog entry. It is the "no cloud" answer, and the fallback UgsRemoteConfigService uses.
 * Used by: Bootstrap (creates it), UgsRemoteConfigService (falls back to it)
 * Depends on: IConfigService, EconomyConfig, SkinDefinition (Core)
 * Notes:
 * - Only holds the reference. It loads nothing, so it is not ILoadable.
 * - If Bootstrap's Economy Config field is empty, the constructor throws at startup, so the values are never missing.
 * - Named after where the values come from (like PlayerPrefsSaveService), so Bootstrap shows the source at a glance.
 */
using System;
using ZENN.Core;

namespace ZENN.Systems
{
    public class ScriptableObjectConfigService : IConfigService
    {
        private readonly EconomyConfig economy;

        public int StartingCoins => economy.StartingCoins;
        public int CoinValue => economy.CoinValue;

        public ScriptableObjectConfigService(EconomyConfig economy)
        {
            // A missing asset fails here with a clear message instead of as a null error later
            this.economy = economy != null
                ? economy
                : throw new ArgumentNullException(nameof(economy), "Assign the Economy Config asset on Bootstrap.");
        }

        public int GetSkinCost(SkinDefinition skin)
        {
            // The catalog price is the default; a negative price in the asset counts as free
            return Math.Max(0, skin.cost);
        }
    }
}