using TMPro;
using UnityEngine;
using UnityEngine.UI;
using ZENN.Core;

/*
    SettingsMenu: the Settings screen's basic controls (the VSync toggle and the Player ID label).
    Opening the screen shows the current VSync choice and which player is signed in; flipping the toggle applies
    and saves it straight away. The account form lives in AccountMenu.

    Terms
    - Player ID label: read each time the screen is enabled, so it is correct even if sign-in finished after the
      game started. It is not refreshed while the screen stays open. It shows "not signed in" after an offline
      start, which is normal, not an error. The label is optional: without it the toggle still works.
    - Namespace: the file sits in Systems/Managers, so it compiles in the Systems assembly, which references
      TextMeshPro. It only reads Core interfaces through Services and never touches the UGS packages.
*/
namespace ZENN.Systems
{
    public class SettingsMenu : MonoBehaviour
    {

        //---------------------------Inspector Configuration------------------------------
        [SerializeField] private Toggle vsyncToggle;
        [SerializeField] private TMP_Text playerIdText;
        [SerializeField] private Toggle vibrationToggle;


        private void OnEnable()
        {
            if (vsyncToggle == null)
            {
                Debug.LogError("SettingsMenu: vsyncToggle is not assigned in the Inspector.", this);
                return;
            }

            if (Services.Settings == null)
            {
                Debug.LogError("SettingsMenu: Services.Settings is null. Did Bootstrap run first?", this);
                return;
            }

            vsyncToggle.onValueChanged.AddListener(OnVSyncChanged);
            vibrationToggle.onValueChanged.AddListener(OnVibrationChanged);
            ShowCurrentSettings();
        }

        private void OnDisable()
        {
            if (vsyncToggle != null)
            {
                vsyncToggle.onValueChanged.RemoveListener(OnVSyncChanged);
            }
            if (vibrationToggle != null) vibrationToggle.onValueChanged.RemoveListener(OnVibrationChanged);
        }

        //=============================================================================================
        // Custom Methods
        //=============================================================================================

        //---------------------------Showing the Current State-------------------------------
        private void ShowCurrentSettings()
        {
            vsyncToggle.SetIsOnWithoutNotify(Services.Settings.Current.VSync);
            vibrationToggle.SetIsOnWithoutNotify(Services.Settings.Current.Vibration);
            ShowPlayerId();
        }

        private void ShowPlayerId()
        {
            if (playerIdText == null) return;

            IAccountService account = Services.Account;
            playerIdText.text = account != null && account.IsSignedIn
                ? $"Player ID: {account.PlayerId}"
                : "Player ID: not signed in";
        }

        //---------------------------Reacting to the Player-------------------------------
        private void OnVSyncChanged(bool isOn)
        {
            if (Services.Settings == null) return;

            GameSettingsData updated = Services.Settings.Current;
            updated.VSync = isOn;
            Services.Settings.Apply(updated);
        }
        private void OnVibrationChanged(bool isOn)
        {
            GameSettingsData updated = Services.Settings.Current;
            updated.Vibration = isOn;
            Services.Settings.Apply(updated);
        }
    }
}