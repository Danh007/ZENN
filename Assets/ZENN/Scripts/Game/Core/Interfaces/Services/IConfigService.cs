/*
 * IConfigService: read-only access to the game's tuning values
 * In practice: economy values like the starting coin balance live in one asset you edit in the Inspector, and services read them through here instead of hard-coding numbers.
 * Used by: WalletService (receives it from Bootstrap)
 * Depends on: EconomyConfig
 * Notes:
 * - Only exposes the economy config for now. Other tuning areas would be added as more properties.
 */
namespace ZENN.Core
{
    public interface IConfigService
    {
        EconomyConfig Economy { get; }
    }
}