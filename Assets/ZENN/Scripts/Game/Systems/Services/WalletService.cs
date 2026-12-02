/*
 * WalletService: holds the player's coin balance and saves every change
 * In practice: a new player starts with the starting coins from EconomyConfig; each coin picked up is added and written to disk straight away, so the balance survives closing the game.
 * Used by: Bootstrap (creates it, publishes it as Services.Wallet, and calls Load once)
 * Depends on: ISaveService, IConfigService (Core)
 * Notes:
 * - First launch is detected by the "wallet_coins" key not existing yet, so a player who really has 0 coins is not given the starting coins again.
 * - AddCoins, TrySpendCoins and SetCoins each write to disk immediately.
 * - A corrupt or negative saved value loads as 0, not as the starting coins.
 */
using System;
using ZENN.Core;

namespace ZENN.Systems
{
    public class WalletService : IWalletService, ILoadable
    {
        private const string WalletCoinsKey = "wallet_coins";

        private readonly ISaveService saveService;
        private readonly IConfigService configService;

        public int Coins { get; private set; }
        public event Action<int> OnCoinsChanged;

        public WalletService(ISaveService saveService, IConfigService configService)
        {
            // Bootstrap always provides both; fail loudly if that ever changes
            this.saveService = saveService ?? throw new ArgumentNullException(nameof(saveService));
            this.configService = configService ?? throw new ArgumentNullException(nameof(configService));
        }

        public void Load()
        {
            if (!saveService.HasKey(WalletCoinsKey))
            {
                // First launch: give the starting coins
                Coins = Math.Max(0, configService.Economy.StartingCoins);
                Save();
            }
            else
            {
                string raw = saveService.GetString(WalletCoinsKey);
                Coins = int.TryParse(raw, out int parsedCoins) && parsedCoins >= 0
                    ? parsedCoins
                    : 0;
            }

            OnCoinsChanged?.Invoke(Coins);
        }

        public void AddCoins(int amount)
        {
            // Zero or negative amounts are ignored; use SetCoins to lower the balance
            if (amount <= 0) return;

            Coins += amount;
            Save();
            OnCoinsChanged?.Invoke(Coins);
        }

        public bool TrySpendCoins(int amount)
        {
            // Refuse invalid amounts and amounts the balance can't cover; nothing changes in that case
            if (amount <= 0 || Coins < amount) return false;

            Coins -= amount;
            Save();
            OnCoinsChanged?.Invoke(Coins);
            return true;
        }

        public void SetCoins(int amount)
        {
            // Clamped so the balance can never go negative
            Coins = Math.Max(0, amount);
            Save();
            OnCoinsChanged?.Invoke(Coins);
        }

        private void Save()
        {
            saveService.SetString(WalletCoinsKey, Coins.ToString());
        }
    }
}