/*
 * IAdsService: rewarded ads, without exposing the ad SDK.
 */
using System;

namespace ZENN.Core
{
    public interface IAdsService
    {
        bool IsRewardedReady { get; }
        void Initialize();

        // onReward runs only if the player earned it
        void ShowRewarded(Action onReward);
    }
}