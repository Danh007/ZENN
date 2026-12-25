/*
 * EconomyConfig: the game's economy-wide default values, editable in the Inspector
 * In practice: change Starting Coins from 100 to 500 and a brand-new save starts with 500 coins; change Coin Value to 2 and every coin pickup pays 2. No code change either way.
 * Used by: ScriptableObjectConfigService (the asset is assigned on Bootstrap)
 * Depends on: UnityEngine
 * Notes:
 * - These are the defaults. When Remote Config provides a value, UgsRemoteConfigService uses that one instead and never writes it back into this asset.
 * - Fields are private, so code can only read the values; change them in the Inspector.
 * - Skin prices are not here: each skin's default price lives on its entry in the SkinCatalog.
 * - New economy-wide values (rewards, gifts) belong here.
 */
using UnityEngine;

namespace ZENN.Core
{
    [CreateAssetMenu(menuName = "Game/Economy Config")]
    public class EconomyConfig : ScriptableObject
    {
        [Header("First Boot")]
        [SerializeField] private int startingCoins = 100;

        [Header("Pickups")]
        [Tooltip("Coins paid for each coin pickup. At least 1.")]
        [Min(1)]
        [SerializeField] private int coinValue = 1;

        public int StartingCoins => startingCoins;
        public int CoinValue => coinValue;
    }
}