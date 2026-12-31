/* 
    LogNotificationService: Editor stand-in. Logs calls and always grants permission. 
*/
using System;
using System.Collections;
using UnityEngine;
using ZENN.Core;

namespace ZENN.Systems
{
    public class LogNotificationService : INotificationService
    {
        public IEnumerator RequestPermission(Action<bool> onDone) { onDone?.Invoke(true); yield break; }
        public void Schedule(string title, string text, DateTime fireTime, TimeSpan repeatEvery)=> Debug.Log($"Reminder '{title}' at {fireTime}, every {repeatEvery}");        
        public void CancelAll() => Debug.Log("Reminders cancelled");
    }
}