using System;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Core.Environments;
using UnityEngine;
using ZENN.Core;

/*
    UgsAccountService: IAccountService backed by Unity Gaming Services.
    At launch it connects to the configured UGS environment and signs in without a login screen: the first launch
    on a phone creates a new player, and every launch after gets the same player back, because the session token
    is stored on the phone. With no network it gives up after a few seconds and the game carries on locally.
    The player can then attach a username and password, or switch to an existing account.

    Terms
    - Environment: a separate set of players, saves and config inside one UGS project ("development" or
      "production"). The name must match the Dashboard exactly (lower case, no spaces). With no name set, UGS
      silently uses production, so an empty name is rejected here.
    - Session token: stored on the phone. Signing in anonymously with a token present returns the player the
      token belongs to, whichever way that player first signed in. This is why an account keeps working
      after a restart.
    - Switching: sign out of the empty anonymous player, then sign in to the account. If that fails (wrong
      password, no network), the anonymous player is restored so the phone is never left signed out.

    Limits: account actions have no timeout of their own (they rely on the UGS request timeout), so the UI
    should disable its buttons while one runs. A second action started meanwhile is refused.
*/
namespace ZENN.Systems
{
    public class UgsAccountService : IAccountService
    {
        //=============================================================================================
        // Class Variables
        //=============================================================================================
        //---------------------------Constants-------------------------------
        private const string NetworkMessage = "Could not reach the server. Check your connection and try again.";
        private const string BusyMessage = "Please wait, another account action is still running.";

        //---------------------------Configuration-------------------------------
        private readonly string _environmentName;
        private readonly int _timeoutSeconds;

        //---------------------------Runtime State-------------------------------
        // The start in progress, shared so two callers never sign in twice
        private Task<bool> _pendingStart;

        private bool _isBusy;

        //---------------------------Public API-------------------------------
        public string EnvironmentName => _environmentName;

        // Checked against the UGS state first: touching AuthenticationService before UGS is initialized throws
        public bool IsSignedIn =>
            UnityServices.State == ServicesInitializationState.Initialized
            && AuthenticationService.Instance.IsSignedIn;

        public string PlayerId => IsSignedIn ? AuthenticationService.Instance.PlayerId : string.Empty;

        public string Username => IsSignedIn
            ? AuthenticationService.Instance.PlayerInfo?.Username ?? string.Empty
            : string.Empty;

        public bool HasAccount => !string.IsNullOrEmpty(Username);

        //=============================================================================================
        // Constructor
        //=============================================================================================
        public UgsAccountService(string environmentName, int timeoutSeconds = 10)
        {
            // An empty name would not fail: UGS would quietly use production
            _environmentName = string.IsNullOrWhiteSpace(environmentName)
                ? throw new ArgumentException("An environment name is required.", nameof(environmentName))
                : environmentName;

            _timeoutSeconds = Math.Max(1, timeoutSeconds);
        }

        //=============================================================================================
        // Custom Methods
        //=============================================================================================

        //---------------------------Starting: anonymous sign-in-------------------------------
        public Task<bool> StartAsync()
        {
            if (_pendingStart != null && !_pendingStart.IsCompleted)
            {
                return _pendingStart;
            }

            _pendingStart = StartWithTimeoutAsync();
            return _pendingStart;
        }

        private async Task<bool> StartWithTimeoutAsync()
        {
            Task<bool> attempt = TryStartAsync();

            if (await NetworkTimeout.FinishesInTimeAsync(attempt, _timeoutSeconds))
            {
                return await attempt;
            }

            // The attempt keeps running in the background; it only stops blocking the game
            Debug.LogWarning($"UgsAccountService: no answer after {_timeoutSeconds}s. Continuing without sign-in.");
            return false;
        }

        private async Task<bool> TryStartAsync()
        {
            try
            {
                // Initialize once per app run; calling it again would be an error
                if (UnityServices.State == ServicesInitializationState.Uninitialized)
                {
                    var options = new InitializationOptions().SetEnvironmentName(_environmentName);
                    await UnityServices.InitializeAsync(options);
                }

                // Sign in once: the stored session token gives back the same player on later launches
                if (!AuthenticationService.Instance.IsSignedIn)
                {
                    await AuthenticationService.Instance.SignInAnonymouslyAsync();
                }

                if (AuthenticationService.Instance.PlayerInfo == null)
                {
                    await RefreshPlayerInfoAsync();
                }

                Debug.Log($"UgsAccountService: signed in to '{_environmentName}' as {AuthenticationService.Instance.PlayerId}");
                return true;
            }
            catch (Exception e)
            {
                // Offline is a normal state, not a crash
                Debug.LogWarning($"UgsAccountService: could not sign in ({e.GetType().Name}): {e.Message}");
                return false;
            }
        }

        //---------------------------Accounts: username and password-------------------------------
        public async Task<AccountResult> CreateAccountAsync(string username, string password)
        {
            if (HasAccount)
            {
                return AccountResult.Failed("This player already has an account.");
            }

            return await RunAccountActionAsync(async () =>
            {
                await AuthenticationService.Instance.AddUsernamePasswordAsync(username, password);
                await RefreshPlayerInfoAsync();
            });
        }

        public async Task<AccountResult> SignInAsync(string username, string password)
        {
            return await RunAccountActionAsync(() => SwitchToAccountAsync(username, password));
        }

        private async Task SwitchToAccountAsync(string username, string password)
        {
            // The game already signed in anonymously and made a new, empty player: sign out of it first
            AuthenticationService.Instance.SignOut();

            try
            {
                await AuthenticationService.Instance.SignInWithUsernamePasswordAsync(username, password);
            }
            catch
            {
                // Wrong password or no network: get the anonymous player back, then report the failure
                await RestoreAnonymousPlayerAsync();
                throw;
            }

            await RefreshPlayerInfoAsync();
        }

        private static async Task RestoreAnonymousPlayerAsync()
        {
            try
            {
                await AuthenticationService.Instance.SignInAnonymouslyAsync();
            }
            catch (Exception e)
            {
                // Still offline: the game plays on the local save, and the next push signs in again
                Debug.LogWarning($"UgsAccountService: could not restore the anonymous player. {e.Message}");
            }
        }

        //---------------------------Running Account Actions-------------------------------
        // Shared by every account action: one at a time, services started first, every failure turned into a message
        private async Task<AccountResult> RunAccountActionAsync(Func<Task> action)
        {
            if (_isBusy)
            {
                return AccountResult.Failed(BusyMessage);
            }

            _isBusy = true;

            try
            {
                // The services must be started, and a player signed in, before any account call
                if (!IsSignedIn && !await StartAsync())
                {
                    return AccountResult.Failed(NetworkMessage);
                }

                await action();
                return AccountResult.Succeeded();
            }
            catch (AuthenticationException e)
            {
                // The package words these for players, e.g. a wrong password or a name already taken
                return Fail(e, e.Message);
            }
            catch (RequestFailedException e)
            {
                return Fail(e, NetworkMessage);
            }
            catch (Exception e)
            {
                return Fail(e, "Something went wrong. Please try again.");
            }
            finally
            {
                _isBusy = false;
            }
        }

        private static AccountResult Fail(Exception e, string messageForPlayer)
        {
            Debug.LogWarning($"UgsAccountService: account action failed ({e.GetType().Name}): {e.Message}");
            return AccountResult.Failed(messageForPlayer);
        }

        // Loads the player's username and linked identities; not fatal if it fails
        private static async Task RefreshPlayerInfoAsync()
        {
            try
            {
                await AuthenticationService.Instance.GetPlayerInfoAsync();
            }
            catch (Exception e)
            {
                Debug.LogWarning($"UgsAccountService: could not read the player's account info. {e.Message}");
            }
        }
    }
}