/*
 * DummyAdsService: stand-in for the Editor. Pays after a short wait, without the SDK.
 */
using System;
using System.Collections;
using UnityEngine;
using ZENN.Core;

namespace ZENN.Systems
{
    public class DummyAdsService : MonoBehaviour, IAdsService
    {
        private const float FakeAdSeconds = 2f;
        private bool isShowing;

        public bool IsRewardedReady => !isShowing;

        public void Initialize() { }

        public void ShowRewarded(Action onReward)
        {
            if (IsRewardedReady) StartCoroutine(FakeAd(onReward));
        }

        private IEnumerator FakeAd(Action onReward)
        {
            isShowing = true;
            yield return new WaitForSecondsRealtime(FakeAdSeconds);
            isShowing = false;
            onReward?.Invoke();
        }
    }
}