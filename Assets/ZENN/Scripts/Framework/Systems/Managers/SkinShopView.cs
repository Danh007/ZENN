/*
 * SkinShopView: the shop screen; builds one card per skin and keeps the cards up to date
 * In practice: opening the shop shows a card for every skin; tapping one buys or equips it, and the cards update straight away.
 * Used by: the shop screen (attached in the Inspector)
 * Depends on: Services.Skins, a SkinShopCard prefab
 * Notes:
 * - Cards are rebuilt every time the view is enabled. The skin list comes from the skin service, so there is no second catalog reference to keep in sync.
 * - Listens to the skin events only while enabled.
 * - The coin count is not shown here; put a WalletTextDisplay on the shop's coin label.
 */
using System.Collections.Generic;
using UnityEngine;
using ZENN.Core;

namespace ZENN.Systems
{
    public class SkinShopView : MonoBehaviour
    {
        [SerializeField] private RectTransform contentContainer;
        [SerializeField] private SkinShopCard cardPrefab;

        private readonly List<SkinShopCard> spawnedCards = new();

        private void OnEnable()
        {
            BuildCards();
            RefreshStates();

            if (Services.Skins != null)
            {
                Services.Skins.OnOwnedSkinsChanged += RefreshStates;
                Services.Skins.OnEquippedSkinChanged += HandleEquippedSkinChanged;
            }
        }

        private void OnDisable()
        {
            if (Services.Skins != null)
            {
                Services.Skins.OnOwnedSkinsChanged -= RefreshStates;
                Services.Skins.OnEquippedSkinChanged -= HandleEquippedSkinChanged;
            }
        }

        public void BuildCards()
        {
            if (contentContainer == null || cardPrefab == null || Services.Skins == null) return;

            // Clear old cards first so re-enabling the view doesn't duplicate them
            for (int i = contentContainer.childCount - 1; i >= 0; i--)
            {
                Destroy(contentContainer.GetChild(i).gameObject);
            }
            spawnedCards.Clear();

            foreach (SkinDefinition skin in Services.Skins.AllSkins)
            {
                SkinShopCard card = Instantiate(cardPrefab, contentContainer);
                card.name = $"SkinCard_{skin.id}";
                card.Bind(skin, HandleCardClicked);
                spawnedCards.Add(card);
            }
        }

        public void RefreshStates()
        {
            for (int i = 0; i < spawnedCards.Count; i++)
            {
                spawnedCards[i].Refresh(Services.Skins);
            }
        }

        // The event passes the skin id; refreshing everything doesn't need it
        private void HandleEquippedSkinChanged(string _)
        {
            RefreshStates();
        }

        private void HandleCardClicked(SkinDefinition skin)
        {
            if (Services.Skins == null) return;

            // Buys the skin if needed, then equips it. A successful change refreshes the cards through the skin events.
            if (!Services.Skins.PurchaseAndEquipSkin(skin.id))
            {
                Debug.Log($"[SkinShop] Not enough coins or unable to equip '{skin.id}'.");
            }
        }
    }
}