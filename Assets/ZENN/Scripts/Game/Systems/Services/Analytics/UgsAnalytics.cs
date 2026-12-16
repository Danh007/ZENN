using Unity.Services.Analytics;
using Unity.Services.Core;
using UnityEngine;
using ZENN.Core;

/*
    UgsAnalytics: sends the game's events to Unity Analytics.
    Event names must match Event Manager exactly.
*/
namespace ZENN.Systems
{
    public class UgsAnalytics : ZENN.Core.IAnalyticsService
    {
        private bool IsReady => UnityServices.State == ServicesInitializationState.Initialized;
        //-----------------------Implementation of IAnalyticsService-----------------------
        private const string GameStartedEvent = "game_started";

        public void GameStarted()
        {
            if (!IsReady) return;
            AnalyticsService.Instance.RecordEvent(GameStartedEvent);
        }

        public void SkinBought(string skinId, int price)
        {
            if (!IsReady) return;
            AnalyticsService.Instance.RecordEvent(new SkinBoughtEvent { SkinId = skinId, Price = price });
            AnalyticsService.Instance.Flush();
        }

        public void LevelStarted(string levelId)
        {
            if (!IsReady) return;
            AnalyticsService.Instance.RecordEvent(new LevelStartedEvent { LevelId = levelId });
        }

        public void CoinCollected(string levelId, int amount)
        {
            if (!IsReady) return;
            AnalyticsService.Instance.RecordEvent(new CoinCollectedEvent { LevelId = levelId, Amount = amount });
        }

        public void LevelEnded(string levelId, int timeSec)
        {
            if (!IsReady) return;
            AnalyticsService.Instance.RecordEvent(new LevelEndedEvent { LevelId = levelId, TimeSec = timeSec });
            AnalyticsService.Instance.Flush();
        }

        public void ConfigAssigned(string assignmentId, int coinValue)
        {
            if (!IsReady) return;
            AnalyticsService.Instance.RecordEvent(new ConfigAssignedEvent { AssignmentId = assignmentId, CoinValue = coinValue });
        }

        //---------------------------Events-------------------------------
        private class SkinBoughtEvent : Unity.Services.Analytics.Event
        {
            public SkinBoughtEvent() : base("skin_bought") { }

            public string SkinId { set { SetParameter("skin_id", value); } }
            public int Price { set { SetParameter("price", value); } }
        }
        private class LevelStartedEvent : Unity.Services.Analytics.Event
        {
            public LevelStartedEvent() : base("level_started") { }
            public string LevelId { set { SetParameter("level_id", value); } }
        }

        private class CoinCollectedEvent : Unity.Services.Analytics.Event
        {
            public CoinCollectedEvent() : base("coin_collected") { }
            public string LevelId { set { SetParameter("level_id", value); } }
            public int Amount { set { SetParameter("amount", value); } }
        }
        private class LevelEndedEvent : Unity.Services.Analytics.Event
        {
            public LevelEndedEvent() : base("level_ended") { }
            public string LevelId { set { SetParameter("level_id", value); } }
            public int TimeSec { set { SetParameter("time_sec", value); } }
        }
        private class ConfigAssignedEvent : Unity.Services.Analytics.Event
        {
            public ConfigAssignedEvent() : base("config_assigned") { }
            public string AssignmentId { set { SetParameter("assignment_id", value); } }
            public int CoinValue { set { SetParameter("coin_value", value); } }
        }
    }
}