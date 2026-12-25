/*
 * AdMobAdsService: rewarded ads through Google Mobile Ads. The only file that uses the SDK.
 * - Google's callbacks arrive off the main thread, so they are queued and run in Update.
 * - Each ad shows once; the next loads when it closes.
 * - A failed load is retried 3 times, then again when the app resumes.
 * - Uses Google's test ad unit. Keep real IDs out of the repo.
 */
using System;
using System.Collections.Concurrent;
using GoogleMobileAds.Api;
using UnityEngine;
using ZENN.Core;

namespace ZENN.Systems
{
    public class AdMobAdsService : MonoBehaviour, IAdsService
    {
        //---------------------------Constants-------------------------------
        private const string AdUnitId = "ca-app-pub-3940256099942544/5224354917";
        private const int MaxRetries = 3;
        private const float RetrySeconds = 30f;

        //---------------------------Runtime State-------------------------------
        private readonly ConcurrentQueue<Action> queue = new ConcurrentQueue<Action>();
        private RewardedAd rewarded;
        private int failedLoads;

        //---------------------------Public API-------------------------------
        public bool IsRewardedReady => rewarded != null && rewarded.CanShowAd();

        public void Initialize()
        {
            MobileAds.Initialize(_ => queue.Enqueue(LoadRewarded));
        }

        public void ShowRewarded(Action onReward)
        {
            if (!IsRewardedReady) return;

            rewarded.Show(_ => queue.Enqueue(() => onReward?.Invoke()));
        }

        //---------------------------Unity Lifecycle-------------------------------
        private void Update()
        {
            while (queue.TryDequeue(out Action action))
                action();
        }

        private void OnApplicationPause(bool paused)
        {
            // Try again if we had given up
            if (!paused && failedLoads > MaxRetries)
            {
                failedLoads = 0;
                LoadRewarded();
            }
        }

        private void OnDestroy() => rewarded?.Destroy();

        //---------------------------Loading-------------------------------
        private void LoadRewarded()
        {
            rewarded?.Destroy();
            rewarded = null;

            RewardedAd.Load(AdUnitId, new AdRequest(),
                (ad, error) => queue.Enqueue(() => OnLoaded(ad, error)));
        }

        private void OnLoaded(RewardedAd ad, LoadAdError error)
        {
            if (error != null || ad == null)
            {
                Debug.LogWarning($"Rewarded ad failed to load: {error}");
                if (++failedLoads <= MaxRetries)
                    Invoke(nameof(LoadRewarded), RetrySeconds);
                return;
            }

            failedLoads = 0;
            rewarded = ad;
            Debug.Log("Rewarded ad loaded.");

            ad.OnAdFullScreenContentClosed += () => queue.Enqueue(LoadRewarded);
            ad.OnAdFullScreenContentFailed += _ => queue.Enqueue(LoadRewarded);
        }
    }
}