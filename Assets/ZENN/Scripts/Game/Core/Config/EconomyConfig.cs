/*
 * EconomyConfig: the game's economy-wide tuning values, editable in the Inspector
 * In practice: change Starting Coins from 100 to 500 and a brand-new save starts with 500 coins, with no code change.
 * Used by: WalletService (StartingCoins)
 * Depends on: UnityEngine
 * Notes:
 * - Fields are private, so code can only read the values; change them in the Inspector.
 * - Skin prices are not here: each skin's price lives on its entry in the SkinCatalog.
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

        public int StartingCoins => startingCoins;
    }
}