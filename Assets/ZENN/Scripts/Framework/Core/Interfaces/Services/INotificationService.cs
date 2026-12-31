/* 
    INotificationService: ask permission, schedule and cancel local reminders. Game code uses only this. 
*/
using System;
using System.Collections;

namespace ZENN.Core
{
    public interface INotificationService
    {
        IEnumerator RequestPermission(Action<bool> onDone);
        void Schedule(string title, string text, DateTime fireTime, TimeSpan repeatEvery);
        void CancelAll();
    }
}