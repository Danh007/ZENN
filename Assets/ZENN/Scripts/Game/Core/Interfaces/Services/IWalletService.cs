/*
 * IWalletService: the player's coin balance and the changes made to it
 * In practice: picking up a coin calls AddCoins(1), buying a skin calls TrySpendCoins(cost), and the on-screen coin label updates itself by listening to OnCoinsChanged.
 * Used by: CoinPickup, WalletTextDisplay, DebugWalletHotkey, SkinService (receives it from Bootstrap)
 * Depends on: nothing
 * Notes:
 * - OnCoinsChanged fires after every change with the new balance. The wallet outlives scenes, so subscribers must unsubscribe when disabled or destroyed.
 * - AddCoins ignores zero and negative amounts. SetCoins clamps to zero.
 * - TrySpendCoins returns false and changes nothing if the amount is zero or negative, or the balance can't cover it.
 */
using System;

namespace ZENN.Core
{
    public interface IWalletService
    {
        int Coins { get; }

        // Fires after every change, with the new balance
        event Action<int> OnCoinsChanged;

        void SetCoins(int amount);
        void AddCoins(int amount);

        // Takes the coins and returns true only if the balance covers it
        bool TrySpendCoins(int amount);
    }
}