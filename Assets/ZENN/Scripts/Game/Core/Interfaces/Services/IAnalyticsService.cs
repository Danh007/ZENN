/*
    IAnalyticsService: the only way the game records analytics events.
    Gameplay and UI code call this and never touch the Unity SDK.
*/
namespace ZENN.Core
{
    public interface IAnalyticsService
    {
        void GameStarted();
        void SkinBought(string skinId, int price);
        void LevelStarted(string levelId);
        void CoinCollected(string levelId, int amount);
        void LevelEnded(string levelId, int timeSec);
        void ConfigAssigned(string assignmentId, int coinValue);
    }
}