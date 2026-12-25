/*
 * ISkinService: which skins exist, which the player owns, which is equipped, and buying or equipping them
 * In practice: tapping a locked skin in the shop calls PurchaseAndEquipSkin; if the player can afford it, the coins are spent, the ball changes appearance and the shop cards update.
 * Used by: SkinShopView, SkinShopCard, EquippedSkinRenderer
 * Depends on: SkinDefinition (Core)
 * Notes:
 * - Both events fire after the change has happened and been saved.
 * - PurchaseAndEquipSkin also works on an already owned skin: it just equips it, at no cost.
 * - GetSkinPrice is the one price the shop shows and a purchase charges (0 is free). It may come from Remote Config.
 * - TryGetEquippedSkin falls back to the default skin when the equipped one can't be found.
 */
using System;
using System.Collections.Generic;

namespace ZENN.Core
{
    public interface ISkinService
    {
        IReadOnlyList<SkinDefinition> AllSkins { get; }

        event Action<string> OnEquippedSkinChanged;
        event Action OnOwnedSkinsChanged;

        bool IsSkinOwned(string skinId);
        bool IsSkinEquipped(string skinId);
        bool TryGetEquippedSkin(out SkinDefinition skin);

        bool EquipSkin(string skinId);
        bool PurchaseAndEquipSkin(string skinId);

        // What the shop shows and what a purchase charges; 0 means free
        int GetSkinPrice(SkinDefinition skin);
    }
}