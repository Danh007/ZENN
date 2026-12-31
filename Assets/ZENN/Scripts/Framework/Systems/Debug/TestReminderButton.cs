using UnityEngine;

namespace ZENN.Systems
{
    public class TestReminderButton : MonoBehaviour
    {
        public void Enable()
        {
            StartCoroutine(Services.Notifications.RequestPermission(allowed =>
            {
                var settings = Services.Settings.Current;
                settings.RemindersOn = allowed;
                Services.Settings.Apply(settings);
                Debug.Log($"Reminders on: {allowed}");
            }));
        }
    }
}