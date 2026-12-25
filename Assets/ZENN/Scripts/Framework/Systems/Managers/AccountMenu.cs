using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using ZENN.Core;

/*
    AccountMenu: the Account screen's logic (username, password, and two buttons).
    "Save my progress" attaches the username and password to the current guest player, so the same player and the
    same cloud save can be reached from another phone. "I have an account" switches to an existing account: it
    signs in, pulls that account's cloud save onto this phone, and reloads the wallet and skins. The screens
    refresh themselves from the services' change events, so the player stays on this screen.

    Terms
    - Guest player: the anonymous player created automatically on first launch. After "Save my progress" the
      form hides, because the player has an account.
    - Switching: signing in to an existing account from a phone that already made a new, empty guest player.
      The empty guest is left behind; this phone's save is replaced by the account's cloud save.
    - Busy: while an action runs, both buttons are disabled and a second action is refused.
    - Format rules (shown by a static hint label in the scene, checked by the server, not here):
      username 3-20 characters (letters, digits, . - @ _), password 8-30 with upper, lower, digit and symbol.
*/
namespace ZENN.Systems
{
    public class AccountMenu : MonoBehaviour
    {
        //=============================================================================================
        // Class Variables
        //=============================================================================================
        //---------------------------Inspector Configuration------------------------------
        [Header("Form")]
        [Tooltip("Parent of the inputs and buttons. Hidden once the player has an account.")]
        [SerializeField] private GameObject accountForm;
        [SerializeField] private TMP_InputField usernameInput;
        [SerializeField] private TMP_InputField passwordInput;
        [SerializeField] private Button createAccountButton;
        [SerializeField] private Button signInButton;

        [Header("Labels (optional)")]
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private TMP_Text playerIdText;
        [SerializeField] private TMP_Text messageText;

        //---------------------------Runtime State-------------------------------
        private bool _isBusy;

        //=============================================================================================
        // Unity Lifecycle Methods
        //=============================================================================================
        private void OnEnable()
        {
            if (!HasRequiredReferences())
            {
                return;
            }

            if (Services.Account == null)
            {
                Debug.LogError("AccountMenu: Services.Account is null. Did Bootstrap run first?", this);
                return;
            }

            createAccountButton.onClick.AddListener(OnCreateAccountClicked);
            signInButton.onClick.AddListener(OnSignInClicked);

            ShowMessage(string.Empty);
            RefreshStatus();
        }

        private void OnDisable()
        {
            if (createAccountButton != null)
            {
                createAccountButton.onClick.RemoveListener(OnCreateAccountClicked);
            }

            if (signInButton != null)
            {
                signInButton.onClick.RemoveListener(OnSignInClicked);
            }
        }

        //=============================================================================================
        // Custom Methods
        //=============================================================================================

        //---------------------------Button Callbacks-------------------------------
        // async void is required for a Button callback; the work itself never throws
        private async void OnCreateAccountClicked()
        {
            if (_isBusy) return;
            await CreateAccountAsync();
        }

        private async void OnSignInClicked()
        {
            if (_isBusy) return;
            await SignInAsync();
        }

        //---------------------------Create Account-------------------------------
        private async Task CreateAccountAsync()
        {
            if (!TryReadCredentials(out string username, out string password)) return;

            StartAction("Creating your account...");
            AccountResult result = await Services.Account.CreateAccountAsync(username, password);

            // The screen was closed while waiting for the network
            if (this == null) return;

            if (result.Ok)
            {
                passwordInput.text = string.Empty;
                FinishAction("Account created. Your progress is now saved to it.");
            }
            else
            {
                FinishAction(result.Message);
            }
        }

        //---------------------------Sign In (Switch Account)-------------------------------
        private async Task SignInAsync()
        {
            if (!TryReadCredentials(out string username, out string password)) return;

            StartAction("Signing in...");
            AccountResult result = await Services.Account.SignInAsync(username, password);

            if (this == null) return;

            if (!result.Ok)
            {
                FinishAction(result.Message);
                return;
            }

            // This phone's save belongs to the old guest player: bring the account's save down
            ShowMessage("Loading your progress...");
            bool pulled = await Services.Sync.PullAsync();

            if (this == null) return;

            if (!pulled)
            {
                FinishAction("Signed in, but your progress could not be loaded. Restart the game to try again.");
                return;
            }

            // The wallet and skins still hold the old values in memory: read the new save.
            // Both announce the change, so the other screens refresh themselves.
            passwordInput.text = string.Empty;
            Services.ReloadSavedData();
            FinishAction("Signed in. Your progress was loaded.");
        }

        //---------------------------Reading the Form-------------------------------
        private bool TryReadCredentials(out string username, out string password)
        {
            username = usernameInput.text.Trim();
            password = passwordInput.text;

            if (username.Length == 0 || password.Length == 0)
            {
                ShowMessage("Enter a username and a password.");
                return false;
            }

            return true;
        }

        //---------------------------Showing the State-------------------------------
        private void RefreshStatus()
        {
            IAccountService account = Services.Account;
            bool hasAccount = account.IsSignedIn && account.HasAccount;

            SetText(statusText, DescribeStatus(account));
            SetText(playerIdText, account.IsSignedIn ? $"Player ID: {account.PlayerId}" : "Player ID: not signed in");

            if (accountForm != null)
            {
                accountForm.SetActive(!hasAccount);
            }
        }

        private static string DescribeStatus(IAccountService account)
        {
            if (!account.IsSignedIn)
            {
                return "Offline: playing as a guest. Progress is saved on this phone.";
            }

            if (account.HasAccount)
            {
                return $"Signed in as {account.Username}";
            }

            return "Guest player. Create an account to keep your progress if you reinstall or change phone.";
        }

        private void StartAction(string message)
        {
            _isBusy = true;
            createAccountButton.interactable = false;
            signInButton.interactable = false;
            ShowMessage(message);
        }

        private void FinishAction(string message)
        {
            _isBusy = false;
            createAccountButton.interactable = true;
            signInButton.interactable = true;
            ShowMessage(message);
            RefreshStatus();
        }

        private void ShowMessage(string message)
        {
            SetText(messageText, message);
        }

        private static void SetText(TMP_Text label, string text)
        {
            if (label != null)
            {
                label.text = text;
            }
        }

        //---------------------------Checking the Setup-------------------------------
        private bool HasRequiredReferences()
        {
            if (usernameInput != null && passwordInput != null && createAccountButton != null && signInButton != null)
            {
                return true;
            }

            Debug.LogError("AccountMenu: the inputs and both buttons must be assigned in the Inspector.", this);
            return false;
        }
    }
}