/*
 * SkinShopCard: one skin's card in the shop (icon, name, and a status of Equipped, Equip or its price)
 * In practice: an unowned skin shows "200 Coins"; after buying it the card reads "Equipped", and the skin that was equipped before now reads "Equip".
 * Used by: SkinShopView (spawns one card per skin from a prefab)
 * Depends on: ISkinService, SkinDefinition (Core), TextMeshPro, UI Button and Image
 * Notes:
 * - The card reads nothing global: the view passes the skin service into Refresh and receives clicks through the callback.
 * - The equipped card's button is disabled.
 * - A skin with price 0 shows "Free". The price comes from the skin service (GetSkinPrice), so it always matches what a purchase charges.
 */
using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using ZENN.Core;

namespace ZENN.Systems
{
    public class SkinShopCard : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private Image iconImage;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text statusText;

        private SkinDefinition boundSkin;
        private Action<SkinDefinition> onClicked;

        public void Bind(SkinDefinition skin, Action<SkinDefinition> clickCallback)
        {
            boundSkin = skin;
            onClicked = clickCallback;

            if (nameText != null)
            {
                nameText.text = string.IsNullOrWhiteSpace(skin.displayName) ? skin.id : skin.displayName;
            }

            if (iconImage != null)
            {
                iconImage.sprite = skin.icon;
                iconImage.enabled = skin.icon != null;
            }

            if (button != null)
            {
                // Bind can be called again on a reused card, so clear the old click first
                button.onClick.RemoveAllListeners();
                button.onClick.AddListener(HandleClick);
            }
        }

        public void Refresh(ISkinService skinService)
        {
            if (skinService == null || statusText == null) return;

            bool equipped = skinService.IsSkinEquipped(boundSkin.id);
            bool owned = skinService.IsSkinOwned(boundSkin.id);

            if (equipped)
            {
                statusText.text = "Equipped";
            }
            else if (owned)
            {
                statusText.text = "Equip";
            }
            else
            {
                int price = skinService.GetSkinPrice(boundSkin);
                statusText.text = price > 0 ? $"{price} Coins" : "Free";
            }

            // The equipped skin has nothing left to click
            if (button != null) button.interactable = !equipped;
        }

        private void HandleClick()
        {
            onClicked?.Invoke(boundSkin);
        }
    }
}