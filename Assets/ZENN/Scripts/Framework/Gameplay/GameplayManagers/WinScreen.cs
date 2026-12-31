/*
 * WinScreen: shown the first time the last checkpoint is reached.
 * - Asks for a reminder only if coins are left, reminders are off and the wait has passed.
 * - "Not now" waits 3 days and skips the system dialog.
 * - Every choice leads back to Home.
 */
using System;
using ZENN.Core;
using UnityEngine;
using ZENN.Systems;

namespace ZENN.Gameplay
{
    public class WinScreen : MonoBehaviour
    {
        [SerializeField] private GameObject panel, controls, question, continueButton;

        private void Start()
        {
            if (LevelStateManager.Current != null) LevelStateManager.Current.LevelWon += Show;
        }

        private void Show()
        {
            Time.timeScale = 0f;
            controls.SetActive(false);
            panel.SetActive(true);

            var settings = Services.Settings.Current;
            int.TryParse(Services.Save.GetString(LevelProgressKeys.CoinsLeftKey), out int left);
            bool ask = left > 0 && !settings.RemindersOn && DateTime.UtcNow.Ticks >= settings.AskAgainAfter;
            question.SetActive(ask);
            continueButton.SetActive(!ask);
        }

        public void Yes()
        {
            question.SetActive(false); // no double taps
            StartCoroutine(Services.Notifications.RequestPermission(allowed =>
            {
                var settings = Services.Settings.Current;
                settings.RemindersOn = allowed;
                Services.Settings.Apply(settings);
                GoHome();
            }));
        }

        public void NotNow()
        {
            var settings = Services.Settings.Current;
            settings.AskAgainAfter = DateTime.UtcNow.AddDays(3).Ticks;
            Services.Settings.Apply(settings);
            GoHome();
        }

        public void GoHome()
        {
            Time.timeScale = 1f;
            Services.Scenes.LoadScene("Home");
        }
    }
}