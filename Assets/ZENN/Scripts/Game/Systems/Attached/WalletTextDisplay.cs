/*
 * WalletTextDisplay: a text label that always shows the player's current coin count
 * In practice: put it on a TextMeshPro object and set the prefix to "Coins: "; the text reads "Coins: 120" and updates the moment a coin is collected or spent.
 * Used by: UI text objects in scenes (attached in the Inspector)
 * Depends on: Services.Wallet, TextMeshProUGUI
 * Notes:
 * - Listens to OnCoinsChanged only while enabled. The wallet outlives scenes, so a missed unsubscribe would leave a dangling listener.
 * - If there is no wallet (a scene played without Bootstrap), it shows 0.
 */
using TMPro;
using UnityEngine;

namespace ZENN.Systems
{
    [RequireComponent(typeof(TextMeshProUGUI))]
    public class WalletTextDisplay : MonoBehaviour
    {
        [SerializeField] private string prefix = "";
        private TextMeshProUGUI label;

        private void Awake()
        {
            label = GetComponent<TextMeshProUGUI>();
        }

        private void OnEnable()
        {
            // Show the current value right away, then follow changes
            Refresh(Services.Wallet?.Coins ?? 0);

            if (Services.Wallet != null)
                Services.Wallet.OnCoinsChanged += Refresh;
        }

        private void OnDisable()
        {
            if (Services.Wallet != null)
                Services.Wallet.OnCoinsChanged -= Refresh;
        }

        private void Refresh(int currentCoins)
        {
            label.text = $"{prefix}{currentCoins}";
        }
    }
}