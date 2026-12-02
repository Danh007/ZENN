/*
 * SkinService: tracks which skins the player owns and has equipped, and handles buying and equipping them
 * In practice: the player taps a locked skin in the shop; if the balance covers the price, the coins are spent, the skin becomes owned and equipped, and the choice is still there after restarting the game.
 * Used by: Bootstrap (creates it, publishes it as Services.Skins, and calls Load once)
 * Depends on: ISaveService, IWalletService (Core), SkinCatalog
 * Notes:
 * - The default skin is always owned, and is equipped when nothing valid is saved.
 * - A skin's price is the cost on its catalog entry (0 is free).
 * - Skin ids are matched ignoring case and surrounding spaces.
 * - Saved as one JSON blob under "skin_service_state_v1". Spending coins and saving ownership are separate writes, so a crash between them could cost coins without granting the skin.
 */
using System;
using System.Collections.Generic;
using UnityEngine;
using ZENN.Core;

namespace ZENN.Systems
{
    public class SkinService : ISkinService, ILoadable
    {
        private const string SaveKey = "skin_service_state_v1";

        [Serializable]
        private class SkinSaveData
        {
            public string equippedSkinId = string.Empty;
            public List<string> ownedSkinIds = new();
        }

        private readonly ISaveService saveService;
        private readonly IWalletService walletService;
        private readonly SkinCatalog catalog;

        private readonly HashSet<string> ownedIds = new(StringComparer.OrdinalIgnoreCase);
        private string equippedSkinId = string.Empty;

        public IReadOnlyList<SkinDefinition> AllSkins => catalog.Skins;

        public event Action<string> OnEquippedSkinChanged;
        public event Action OnOwnedSkinsChanged;

        public SkinService(
            ISaveService saveService,
            IWalletService walletService,
            SkinCatalog catalog)
        {
            // Bootstrap always provides all three; fail loudly if that ever changes
            this.saveService = saveService ?? throw new ArgumentNullException(nameof(saveService));
            this.walletService = walletService ?? throw new ArgumentNullException(nameof(walletService));
            this.catalog = catalog != null
                ? catalog
                : throw new ArgumentNullException(nameof(catalog), "Assign the Skin Catalog on Bootstrap.");
        }

        public bool IsSkinOwned(string skinId)
        {
            if (string.IsNullOrWhiteSpace(skinId)) return false;
            return ownedIds.Contains(skinId.Trim());
        }

        public bool IsSkinEquipped(string skinId)
        {
            if (string.IsNullOrWhiteSpace(skinId) || string.IsNullOrWhiteSpace(equippedSkinId))
                return false;

            return string.Equals(equippedSkinId, skinId.Trim(), StringComparison.OrdinalIgnoreCase);
        }

        public bool TryGetEquippedSkin(out SkinDefinition skin)
        {
            // Falls back to the default skin if the equipped id isn't in the catalog
            return catalog.TryGetSkin(equippedSkinId, out skin) || catalog.TryGetDefaultSkin(out skin);
        }

        public bool EquipSkin(string skinId)
        {
            if (string.IsNullOrWhiteSpace(skinId)) return false;

            string normalizedId = skinId.Trim();

            if (!IsSkinOwned(normalizedId))
            {
                Debug.LogWarning($"[SkinService] Cannot equip unowned skin '{normalizedId}'.", catalog);
                return false;
            }

            if (!catalog.TryGetSkin(normalizedId, out _))
            {
                Debug.LogWarning($"[SkinService] Skin '{normalizedId}' not found in catalog.", catalog);
                return false;
            }

            if (string.Equals(equippedSkinId, normalizedId, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            equippedSkinId = normalizedId;
            Save();
            OnEquippedSkinChanged?.Invoke(equippedSkinId);
            return true;
        }

        public bool PurchaseAndEquipSkin(string skinId)
        {
            if (string.IsNullOrWhiteSpace(skinId)) return false;

            string normalizedId = skinId.Trim();

            if (IsSkinOwned(normalizedId))
            {
                return EquipSkin(normalizedId);
            }

            // Never charge for a skin that doesn't exist
            if (!catalog.TryGetSkin(normalizedId, out SkinDefinition skin))
            {
                Debug.LogWarning($"[SkinService] Skin '{normalizedId}' not found in catalog.", catalog);
                return false;
            }

            // Free skins skip the wallet; otherwise the purchase fails if the balance can't cover the price
            if (skin.cost > 0 && !walletService.TrySpendCoins(skin.cost))
            {
                return false;
            }

            ownedIds.Add(normalizedId);
            equippedSkinId = normalizedId;

            Save();
            OnOwnedSkinsChanged?.Invoke();
            OnEquippedSkinChanged?.Invoke(equippedSkinId);
            return true;
        }

        public void Load()
        {
            ownedIds.Clear();
            equippedSkinId = string.Empty;

            if (saveService.TryLoadObject(SaveKey, out SkinSaveData data))
            {
                foreach (string id in data.ownedSkinIds)
                {
                    if (!string.IsNullOrWhiteSpace(id))
                    {
                        ownedIds.Add(id.Trim());
                    }
                }

                if (!string.IsNullOrWhiteSpace(data.equippedSkinId))
                {
                    equippedSkinId = data.equippedSkinId.Trim();
                }
            }

            EnsureDefaultSkinState();
        }

        private void Save()
        {
            saveService.SaveObject(SaveKey, new SkinSaveData
            {
                equippedSkinId = equippedSkinId,
                ownedSkinIds = new List<string>(ownedIds)
            });
        }

        private void EnsureDefaultSkinState()
        {
            if (!catalog.TryGetDefaultSkin(out SkinDefinition defaultSkin) || string.IsNullOrWhiteSpace(defaultSkin.id))
                return;

            string defaultId = defaultSkin.id.Trim();
            ownedIds.Add(defaultId);

            // Nothing equipped, or the saved skin isn't owned: use the default
            if (string.IsNullOrWhiteSpace(equippedSkinId) || !IsSkinOwned(equippedSkinId))
            {
                equippedSkinId = defaultId;
            }
        }
    }
}