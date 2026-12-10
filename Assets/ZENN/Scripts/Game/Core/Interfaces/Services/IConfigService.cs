/*
 * IConfigService: read-only access to the game's tuning values
 * In practice: the wallet asks for the starting coins, a coin pickup asks what it is worth, and the skin service asks what a skin costs. They never know whether the answer came from the Inspector or from the cloud.
 * Used by: WalletService, SkinService, CoinPickup (through Services.Config)
 * Depends on: SkinDefinition (Core)
 * Notes:
 * - Every value has a default in the game, so the answer is always usable, even offline.
 * - GetSkinCost returns coins; 0 means free. It starts from the price on the skin's catalog entry.
 * - Values are read-only. Nothing outside the config services can change them.
 */
namespace ZENN.Core
{
    public interface IConfigService
    {
        int StartingCoins { get; }
        int CoinValue { get; }
        int GetSkinCost(SkinDefinition skin);
    }
}