/*
 * PauseMenu: freezes a level when the player is interrupted.
 * - Pauses on focus lost, app pause or the pause button. Only Resume unfreezes.
 * - Does nothing if time is already stopped, so it never covers the win screen.
 * - Lives on the level's Canvas, which must stay active.
 */
using UnityEngine;

namespace ZENN.Systems
{
    public class PauseMenu : MonoBehaviour
    {
        //---------------------------Inspector Configuration-------------------------------
        [SerializeField] private GameObject panel;    // the pause screen
        [SerializeField] private GameObject controls; // joystick and other gameplay UI

        private void OnApplicationPause(bool paused)
        {
            if (paused) Pause();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus) Pause();
        }

        public void Pause()
        {
            // Already frozen (paused, or later the win screen): leave it alone
            if (Time.timeScale == 0f) return;

            Time.timeScale = 0f;
            panel.SetActive(true);
            controls.SetActive(false);
        }

        public void Resume()
        {
            panel.SetActive(false);
            controls.SetActive(true);
            Time.timeScale = 1f;
        }

        // Time scale survives a scene change, so never leave it at 0
        private void OnDestroy() => Time.timeScale = 1f;
    }
}