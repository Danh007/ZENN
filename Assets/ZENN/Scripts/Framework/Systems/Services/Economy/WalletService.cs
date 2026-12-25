using System;
using ZENN.Core;

/*
    WalletService: holds the player's coin balance and saves every change.
    A new player starts with the starting coins from the config. Each change is saved on the phone straight away
    and reaches the cloud at the next checkpoint, never per change.

    Terms
    - Starting coins: given once, on the first launch. First launch means the coins key does not exist yet, so a
      player who really has 0 coins is not given them again. Bootstrap pulls the cloud save before Load(), so a
      balance that exists only in the cloud also counts as "not a first launch".
    - Config: where the starting coins come from. It can be the Remote Config value, which is why Bootstrap
      fetches Remote Config before calling Load().
    - Corrupt value: a saved balance that is unreadable or negative loads as 0, not as the starting coins.
*/
namespace ZENN.Systems
{
    public class WalletService : IWalletService, ILoadable
    {
        //=============================================================================================
        // Class Variables
        //=============================================================================================
        //---------------------------Constants-------------------------------
        // Also read by ProgressScore, which compares coins between saves
        internal const string CoinsKey = "wallet_coins";

        //---------------------------Dependencies-------------------------------
        private readonly ISaveService _saveService;
        private readonly IConfigService _configService;

        //---------------------------Public API-------------------------------
        public int Coins { get; private set; }
        public event Action<int> OnCoinsChanged;

        //=============================================================================================
        // Constructor
        //=============================================================================================
        public WalletService(ISaveService saveService, IConfigService configService)
        {
            // Bootstrap always provides both; fail loudly if that ever changes
            _saveService = saveService ?? throw new ArgumentNullException(nameof(saveService));
            _configService = configService ?? throw new ArgumentNullException(nameof(configService));
        }

        //=============================================================================================
        // Custom Methods
        //=============================================================================================

        //---------------------------Loading-------------------------------
        public void Load()
        {
            if (_saveService.HasKey(CoinsKey))
            {
                Coins = ReadSavedCoins();
            }
            else
            {
                // First launch: give the starting coins
                Coins = Math.Max(0, _configService.StartingCoins);
                SaveCoins();
            }

            OnCoinsChanged?.Invoke(Coins);
        }

        private int ReadSavedCoins()
        {
            string raw = _saveService.GetString(CoinsKey);
            return int.TryParse(raw, out int coins) && coins >= 0 ? coins : 0;
        }

        //---------------------------Changing the Balance-------------------------------
        public void AddCoins(int amount)
        {
            // Zero or negative amounts are ignored; use SetCoins to lower the balance
            if (amount <= 0) return;

            ChangeBalance(Coins + amount);
        }

        public bool TrySpendCoins(int amount)
        {
            // Refuse invalid amounts and amounts the balance can't cover; nothing changes in that case
            if (amount <= 0 || Coins < amount) return false;

            ChangeBalance(Coins - amount);
            return true;
        }

        public void SetCoins(int amount)
        {
            // Clamped so the balance can never go negative
            ChangeBalance(Math.Max(0, amount));
        }

        // The one place a balance change is applied, saved and announced
        private void ChangeBalance(int newBalance)
        {
            Coins = newBalance;
            SaveCoins();
            OnCoinsChanged?.Invoke(Coins);
        }

        //---------------------------Saving-------------------------------
        private void SaveCoins()
        {
            _saveService.SetString(CoinsKey, Coins.ToString());
        }
    }
}