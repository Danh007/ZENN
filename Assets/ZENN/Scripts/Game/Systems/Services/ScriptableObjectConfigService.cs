/*
 * ScriptableObjectConfigService: IConfigService backed by a ScriptableObject asset
 * In practice: Bootstrap hands it the Economy Config asset assigned in the Inspector, and every service reading Services.Config gets its values from that asset.
 * Used by: Bootstrap (creates it and publishes it as Services.Config)
 * Depends on: IConfigService, EconomyConfig (Core)
 * Notes:
 * - Only holds the reference. It loads nothing, so it is not ILoadable.
 * - If Bootstrap's Economy Config field is empty, the constructor throws at startup, so Economy is never null.
 * - Named after where the values come from (like PlayerPrefsSaveService), so Bootstrap shows the source at a glance and a future RemoteConfigService could sit beside it.
 */
using System;
using ZENN.Core;

namespace ZENN.Systems
{
    public class ScriptableObjectConfigService : IConfigService
    {
        public EconomyConfig Economy { get; }

        public ScriptableObjectConfigService(EconomyConfig economy)
        {
            // A missing asset fails here with a clear message instead of as a null error later
            Economy = economy != null
                ? economy
                : throw new ArgumentNullException(nameof(economy), "Assign the Economy Config asset on Bootstrap.");
        }
    }
}