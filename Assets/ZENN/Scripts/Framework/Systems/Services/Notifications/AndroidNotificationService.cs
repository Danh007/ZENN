#if UNITY_ANDROID
using System;
using System.Collections;
using Unity.Notifications.Android;
using ZENN.Core;

namespace ZENN.Systems
{
    public class AndroidNotificationService : INotificationService
    {
        private const string ChannelId = "reminders";

        public AndroidNotificationService()
        {
            // No registered channel, no notification
            AndroidNotificationCenter.RegisterNotificationChannel(new AndroidNotificationChannel(
                ChannelId, "Reminders", "Coins still waiting to be found", Importance.Default));
        }

        public IEnumerator RequestPermission(Action<bool> onDone)
        {
            var request = new PermissionRequest(); // shows the dialog on Android 13+
            while (request.Status == PermissionStatus.RequestPending) yield return null;
            onDone?.Invoke(request.Status == PermissionStatus.Allowed);
        }

        public void Schedule(string title, string text, DateTime fireTime, TimeSpan repeatEvery)
        {
            var notification = new AndroidNotification
            {
                Title = title, Text = text, FireTime = fireTime, SmallIcon = "icon_0",
                RepeatInterval = repeatEvery
            };
            AndroidNotificationCenter.SendNotification(notification, ChannelId);
        }

        public void CancelAll() => AndroidNotificationCenter.CancelAllNotifications();
    }
}
#endif