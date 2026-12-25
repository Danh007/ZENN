/*
 * RewardedAdButton: "watch an ad for coins". Enabled only while an ad is ready; pays only from the reward callback.
 */
using UnityEngine;
using UnityEngine.UI;

namespace ZENN.Systems
{
    [RequireComponent(typeof(Button))]
    public class RewardedAdButton : MonoBehaviour
    {
        [Min(1)]
        [SerializeField] private int rewardCoins = 50;

        private Button button;

        private void Awake()
        {
            button = GetComponent<Button>();
            button.onClick.AddListener(ShowAd);
        }

        private void Update()
        {
            button.interactable = Services.Ads != null && Services.Ads.IsRewardedReady;
        }

        private void ShowAd()
        {
            button.interactable = false;
            Services.Ads?.ShowRewarded(GiveReward);
        }

        // The wallet saves as soon as coins are added
        private void GiveReward() => Services.Wallet?.AddCoins(rewardCoins);
    }
}