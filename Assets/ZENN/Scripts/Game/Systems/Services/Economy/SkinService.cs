using System;
using System.Collections.Generic;
using UnityEngine;
using ZENN.Core;

/*
    SkinService: tracks which skins the player owns and has equipped, and handles buying and equipping them.
    The player taps a locked skin; if the balance covers the price, the coins are spent, the skin becomes owned
    and equipped, and the choice is still there after restarting the game.

    Terms
    - Default skin: always owned, and equipped when nothing valid is saved. It is added when the service loads,
      so a player who never bought anything has no saved skin state at all.
    - Skin id: matched ignoring case and surrounding spaces.
    - Price: always asked from the config service, so the shop shows exactly what a purchase charges.
      0 means free.

    Known limit: spending coins and saving ownership are two separate writes, so a crash between them could
    cost coins without granting the skin.
*/
namespace ZENN.Systems
{
    public class SkinService : ISkinService, ILoadable
    {
        //=============================================================================================
        // Class Variables
        //=============================================================================================
        //---------------------------Constants-------------------------------
        // Also read by ProgressScore, which counts owned skins between saves
        internal const string StateKey = "skin_service_state_v1";

        //---------------------------Saved Data Shape-------------------------------
        // Saved as one JSON blob under StateKey. Renaming a field breaks existing saves.
        [Serializable]
        internal class SkinSaveData
        {
            public string equippedSkinId = string.Empty;
            public List<string> ownedSkinIds = new List<string>();
        }

        //---------------------------Dependencies-------------------------------
        private readonly ISaveService _saveService;
        private readonly IWalletService _walletService;
        private readonly IConfigService _configService;
        private readonly SkinCatalog _catalog;

        //---------------------------Runtime State-------------------------------
        private readonly HashSet<string> _ownedIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private string _equippedSkinId = string.Empty;

        //---------------------------Public API-------------------------------
        public IReadOnlyList<SkinDefinition> AllSkins => _catalog.Skins;

        public event Action<string> OnEquippedSkinChanged;
        public event Action OnOwnedSkinsChanged;

        //=============================================================================================
        // Constructor
        //=============================================================================================
        public SkinService(
            ISaveService saveService,
            IWalletService walletService,
            IConfigService configService,
            SkinCatalog catalog)
        {
            // Bootstrap always provides all four; fail loudly if that ever changes
            _saveService = saveService ?? throw new ArgumentNullException(nameof(saveService));
            _walletService = walletService ?? throw new ArgumentNullException(nameof(walletService));
            _configService = configService ?? throw new ArgumentNullException(nameof(configService));
            _catalog = catalog != null
                ? catalog
                : throw new ArgumentNullException(nameof(catalog), "Assign the Skin Catalog on Bootstrap.");
        }

        //=============================================================================================
        // Custom Methods
        //=============================================================================================

        //---------------------------Loading-------------------------------
        public void Load()
        {
            _ownedIds.Clear();
            _equippedSkinId = string.Empty;

            if (_saveService.TryLoadObject(StateKey, out SkinSaveData data))
            {
                ReadSavedState(data);
            }

            EnsureDefaultSkinState();

            // Announce the loaded state, like WalletService does. At startup nobody listens yet; after an
            // account switch this is what makes the shop and the equipped skin show the new save.
            OnOwnedSkinsChanged?.Invoke();
            OnEquippedSkinChanged?.Invoke(_equippedSkinId);
        }

        private void ReadSavedState(SkinSaveData data)
        {
            foreach (string id in data.ownedSkinIds)
            {
                if (!string.IsNullOrWhiteSpace(id))
                {
                    _ownedIds.Add(id.Trim());
                }
            }

            if (!string.IsNullOrWhiteSpace(data.equippedSkinId))
            {
                _equippedSkinId = data.equippedSkinId.Trim();
            }
        }

        private void EnsureDefaultSkinState()
        {
            if (!_catalog.TryGetDefaultSkin(out SkinDefinition defaultSkin) || string.IsNullOrWhiteSpace(defaultSkin.id))
                return;

            string defaultId = defaultSkin.id.Trim();
            _ownedIds.Add(defaultId);

            // Nothing equipped, or the saved skin isn't owned: use the default
            if (string.IsNullOrWhiteSpace(_equippedSkinId) || !IsSkinOwned(_equippedSkinId))
            {
                _equippedSkinId = defaultId;
            }
        }

        //---------------------------Asking-------------------------------
        public int GetSkinPrice(SkinDefinition skin)
        {
            // One place decides the price, so the shop shows exactly what a purchase charges
            return _configService.GetSkinCost(skin);
        }

        public bool IsSkinOwned(string skinId)
        {
            if (string.IsNullOrWhiteSpace(skinId)) return false;
            return _ownedIds.Contains(skinId.Trim());
        }

        public bool IsSkinEquipped(string skinId)
        {
            if (string.IsNullOrWhiteSpace(skinId) || string.IsNullOrWhiteSpace(_equippedSkinId))
                return false;

            return string.Equals(_equippedSkinId, skinId.Trim(), StringComparison.OrdinalIgnoreCase);
        }

        public bool TryGetEquippedSkin(out SkinDefinition skin)
        {
            // Falls back to the default skin if the equipped id isn't in the catalog
            return _catalog.TryGetSkin(_equippedSkinId, out skin) || _catalog.TryGetDefaultSkin(out skin);
        }

        //---------------------------Equipping-------------------------------
        public bool EquipSkin(string skinId)
        {
            if (string.IsNullOrWhiteSpace(skinId)) return false;

            string normalizedId = skinId.Trim();

            if (!IsSkinOwned(normalizedId))
            {
                Debug.LogWarning($"[SkinService] Cannot equip unowned skin '{normalizedId}'.", _catalog);
                return false;
            }

            if (!_catalog.TryGetSkin(normalizedId, out _))
            {
                Debug.LogWarning($"[SkinService] Skin '{normalizedId}' not found in catalog.", _catalog);
                return false;
            }

            // Already equipped: nothing to change or save
            if (string.Equals(_equippedSkinId, normalizedId, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            _equippedSkinId = normalizedId;
            SaveState();
            OnEquippedSkinChanged?.Invoke(_equippedSkinId);
            return true;
        }

        //---------------------------Buying-------------------------------
        public bool PurchaseAndEquipSkin(string skinId)
        {
            if (string.IsNullOrWhiteSpace(skinId)) return false;

            string normalizedId = skinId.Trim();

            if (IsSkinOwned(normalizedId))
            {
                return EquipSkin(normalizedId);
            }

            // Never charge for a skin that doesn't exist
            if (!_catalog.TryGetSkin(normalizedId, out SkinDefinition skin))
            {
                Debug.LogWarning($"[SkinService] Skin '{normalizedId}' not found in catalog.", _catalog);
                return false;
            }

            if (!TryPay(skin))
            {
                return false;
            }

            _ownedIds.Add(normalizedId);
            _equippedSkinId = normalizedId;

            SaveState();
            Services.Analytics?.SkinBought(normalizedId, GetSkinPrice(skin));
            OnOwnedSkinsChanged?.Invoke();
            OnEquippedSkinChanged?.Invoke(_equippedSkinId);
            return true;
        }

        // Free skins skip the wallet; otherwise the purchase fails if the balance can't cover the price
        private bool TryPay(SkinDefinition skin)
        {
            int price = GetSkinPrice(skin);
            return price <= 0 || _walletService.TrySpendCoins(price);
        }

        //---------------------------Saving-------------------------------
        private void SaveState()
        {
            _saveService.SaveObject(StateKey, new SkinSaveData
            {
                equippedSkinId = _equippedSkinId,
                ownedSkinIds = new List<string>(_ownedIds)
            });
        }
    }
}