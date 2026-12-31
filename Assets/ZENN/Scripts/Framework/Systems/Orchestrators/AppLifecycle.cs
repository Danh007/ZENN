/*
 * AppLifecycle: keeps at most one return reminder pending.
 * - Cancels on leaving and on returning, so reminders never stack.
 * - Schedules on leaving, only if reminders are on and the level still has coins left.
 * - First fires DelayMinutes later (moved into 09:00-22:00), then repeats daily until the player returns.
 * - The text uses the coins-left count saved by LevelStateManager.
 * - Added by Bootstrap, so it survives scene loads. Bootstrap also cancels at launch.
 */
using System;
using UnityEngine;
using ZENN.Core;

namespace ZENN.Systems
{
    public class AppLifecycle : MonoBehaviour
    {
        //---------------------------Constants-------------------------------
        private const int DelayMinutes = 60;
        private const int RepeatDays = 1;
        private const int EarliestHour = 9;
        private const int LatestHour = 22;

        private void OnApplicationPause(bool paused)
        {
            if (Services.Notifications == null) return;

            // Leaving or returning, the old reminder goes
            Services.Notifications.CancelAll();

            if (paused)
            {
                ScheduleReminder();
            }
        }

        //=============================================================================================
        // Custom Methods
        //=============================================================================================

        //---------------------------Scheduling-------------------------------
        private void ScheduleReminder()
        {
            if (Services.Settings == null || Services.Save == null) return;
            if (!Services.Settings.Current.RemindersOn) return;

            // Nothing left to find means nothing true to say
            int.TryParse(Services.Save.GetString(LevelProgressKeys.CoinsLeftKey), out int left);
            if (left <= 0) return;

            string title = left == 1 ? "1 coin is still hiding" : $"{left} coins are still hiding";
            string text = left == 1 ? "Go back and find it!" : "Go back and find them!";
            DateTime fireTime = AwakeHours(DateTime.Now.AddMinutes(DelayMinutes));

            Services.Notifications.Schedule(title, text, fireTime, TimeSpan.FromDays(RepeatDays));
        }

        //---------------------------Timing-------------------------------
        // Never wake anyone up: a night time moves to the next morning
        private static DateTime AwakeHours(DateTime time)
        {
            if (time.Hour < EarliestHour) return time.Date.AddHours(EarliestHour);
            if (time.Hour >= LatestHour) return time.Date.AddDays(1).AddHours(EarliestHour);
            return time;
        }
    }
}