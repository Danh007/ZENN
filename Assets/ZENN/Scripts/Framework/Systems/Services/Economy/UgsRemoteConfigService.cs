using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Services.RemoteConfig;
using UnityEngine;
using ZENN.Core;

/*
    UgsRemoteConfigService: IConfigService that uses Remote Config values from the cloud when it has them,
    and the game's own assets for everything else.
    Change coin_value from 1 to 2 in the Dashboard and publish: the next time the game starts online, every coin
    pays 2, with no new build. Offline, or when a value is missing or invalid, the asset value is used.

    Terms
    - Fallback: the config service built from the game's assets (EconomyConfig and the Skin Catalog). Every
      value below starts as the fallback's value and is replaced only by a valid cloud value.
    - Publish: Dashboard changes reach players only after Publish, and only in that environment.
    - Dashboard keys (must match exactly): starting_coins (Integer), coin_value (Integer), skin_prices (JSON,
      like {"prices":[{"id":"gold","cost":80}]}). JsonUtility cannot read a plain id-to-price object, so the
      list shape is needed.
    - starting_coins only matters for a brand-new save: the wallet reads it once, on first launch.

    Rules: cloud values are read once, after a fetch that answered in time. A late answer is ignored, so values
    never change mid-session. Every cloud value is checked: starting_coins must be 0 or more, coin_value 1 or
    more, a skin price above 0 (so a typo cannot make a skin free). An invalid value is logged and ignored.
    The class is named Ugs... because Unity already has a static class called RemoteConfigService.
*/
namespace ZENN.Systems
{
    public class UgsRemoteConfigService : IConfigService
    {
        //=============================================================================================
        // Class Variables
        //=============================================================================================
        //---------------------------Constants-------------------------------
        private const string StartingCoinsKey = "starting_coins";
        private const string CoinValueKey = "coin_value";
        private const string SkinPricesKey = "skin_prices";

        //---------------------------Cloud Data Shape-------------------------------
        [Serializable]
        private class SkinPriceList
        {
            public List<SkinPriceEntry> prices = new List<SkinPriceEntry>();
        }

        [Serializable]
        private class SkinPriceEntry
        {
            public string id;
            public int cost;
        }

        // Remote Config wants both of these; empty until we target groups of players
        private struct UserAttributes { }
        private struct AppAttributes { }

        //---------------------------Dependencies-------------------------------
        private readonly IConfigService _fallback;
        private readonly IAccountService _account;
        private readonly int _timeoutSeconds;

        //---------------------------Runtime State-------------------------------
        private readonly Dictionary<string, int> _cloudSkinPrices = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        private int _startingCoins;
        private int _coinValue;

        //---------------------------Public API-------------------------------
        public int StartingCoins => _startingCoins;
        public int CoinValue => _coinValue;
        public string AssignmentId { get; private set; } = string.Empty;
        //=============================================================================================
        // Constructor
        //=============================================================================================
        public UgsRemoteConfigService(IConfigService fallback, IAccountService account, int timeoutSeconds = 10)
        {
            _fallback = fallback ?? throw new ArgumentNullException(nameof(fallback));
            _account = account ?? throw new ArgumentNullException(nameof(account));
            _timeoutSeconds = Math.Max(1, timeoutSeconds);

            // Until a fetch succeeds, every answer is the asset value
            _startingCoins = _fallback.StartingCoins;
            _coinValue = _fallback.CoinValue;
        }

        //=============================================================================================
        // Custom Methods
        //=============================================================================================

        //---------------------------Skin Prices-------------------------------
        public int GetSkinCost(SkinDefinition skin)
        {
            string id = skin.id?.Trim();

            if (!string.IsNullOrEmpty(id) && _cloudSkinPrices.TryGetValue(id, out int price))
            {
                return price;
            }

            return _fallback.GetSkinCost(skin);
        }

        //---------------------------Fetching-------------------------------
        // Never throws. Returns true when cloud values were read; false means every value comes from the assets.
        public async Task<bool> FetchAsync()
        {
            if (!_account.IsSignedIn)
            {
                Debug.LogWarning("UgsRemoteConfigService: not signed in, skipping the fetch.");
                return false;
            }

            Task<bool> fetch = TryFetchAsync();

            // A late answer is dropped on purpose, so values never change in the middle of a session
            if (!await NetworkTimeout.FinishesInTimeAsync(fetch, _timeoutSeconds))
            {
                Debug.LogWarning($"UgsRemoteConfigService: no answer after {_timeoutSeconds}s. Using the values from the game's assets.");
                return false;
            }

            if (!await fetch)
            {
                return false;
            }

            ReadCloudValues();
            return true;
        }

        private async Task<bool> TryFetchAsync()
        {
            try
            {
                await RemoteConfigService.Instance.FetchConfigsAsync(new UserAttributes(), new AppAttributes());
                return true;
            }
            catch (Exception e)
            {
                // Offline is a normal state, not a crash
                Debug.LogWarning($"UgsRemoteConfigService: fetch failed ({e.GetType().Name}): {e.Message}");
                return false;
            }
        }

        //---------------------------Reading Cloud Values-------------------------------
        private void ReadCloudValues()
        {
            string assignmentId = RemoteConfigService.Instance.appConfig.assignmentId;
            AssignmentId = string.IsNullOrEmpty(assignmentId) ? "none" : assignmentId;
            // Every value is recomputed from the fallback, so a key removed from the Dashboard stops applying
            _startingCoins = ReadInt(StartingCoinsKey, _fallback.StartingCoins, minimum: 0);
            _coinValue = ReadInt(CoinValueKey, _fallback.CoinValue, minimum: 1);
            ReadSkinPrices(RemoteConfigService.Instance.appConfig.GetJson(SkinPricesKey, string.Empty));

            Debug.Log($"UgsRemoteConfigService: fetched. {StartingCoinsKey}={_startingCoins}, {CoinValueKey}={_coinValue}, skin prices from the cloud: {_cloudSkinPrices.Count}");
        }

        // The asset value is the GetInt default, so a missing key is simply the asset value
        private static int ReadInt(string key, int assetValue, int minimum)
        {
            int value = RemoteConfigService.Instance.appConfig.GetInt(key, assetValue);

            if (value < minimum)
            {
                Debug.LogWarning($"UgsRemoteConfigService: '{key}' is {value} but must be at least {minimum}. Ignored; using the asset value.");
                return assetValue;
            }

            return value;
        }

        private void ReadSkinPrices(string json)
        {
            _cloudSkinPrices.Clear();

            // Key not in the Dashboard: normal
            if (string.IsNullOrWhiteSpace(json)) return;

            SkinPriceList list;

            try
            {
                list = JsonUtility.FromJson<SkinPriceList>(json);
            }
            catch (ArgumentException e)
            {
                Debug.LogWarning($"UgsRemoteConfigService: '{SkinPricesKey}' is not valid JSON. Ignored; using the catalog prices. {e.Message}");
                return;
            }

            if (list?.prices == null) return;

            foreach (SkinPriceEntry entry in list.prices)
            {
                AddSkinPrice(entry);
            }
        }

        private void AddSkinPrice(SkinPriceEntry entry)
        {
            string id = entry?.id?.Trim();

            if (string.IsNullOrEmpty(id))
            {
                Debug.LogWarning($"UgsRemoteConfigService: a '{SkinPricesKey}' entry has no id. Ignored.");
                return;
            }

            // Above 0 only: a typo must not turn a skin free
            if (entry.cost <= 0)
            {
                Debug.LogWarning($"UgsRemoteConfigService: '{SkinPricesKey}' gives '{id}' a price of {entry.cost}. Ignored; using the catalog price.");
                return;
            }

            _cloudSkinPrices[id] = entry.cost;
        }
    }
}