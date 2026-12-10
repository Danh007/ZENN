using System.Threading.Tasks;

/*
    IAccountService: who the player is, and how they sign in.
    Bootstrap awaits StartAsync() once at launch: the player signs in anonymously, with no login screen.
    Later the player can attach a username and password to that same player (CreateAccountAsync), or, on a
    reinstalled or new phone, switch to an existing account (SignInAsync).

    None of the calls throw. StartAsync returns false when sign-in did not happen (offline, timeout, bad setup)
    and the game carries on with the local save. CreateAccountAsync and SignInAsync return an AccountResult
    whose message can be shown to the player.

    Terms
    - Anonymous player: created automatically on first launch. It exists on this install only: uninstall or
      clear storage and nobody can reach it again.
    - Account: a username and password attached to a player. It is what brings the same player, and the same
      cloud save, back on another phone. Username: 3-20 characters (letters, digits, . - @ _).
      Password: 8-30 characters with an upper case letter, a lower case letter, a digit and a symbol.
    - Switching: signing in to an existing account from a phone that already signed in anonymously. The new,
      empty anonymous player is left behind on the server. After a switch, pull the cloud save and reload.
    - Live values: IsSignedIn, PlayerId, Username and HasAccount are read when asked. Don't cache them,
      because a slow sign-in can still finish later.
*/
namespace ZENN.Core
{
    public interface IAccountService
    {
        //=============================================================================================
        // Interface Members
        //=============================================================================================

        //---------------------------Who the Player Is-------------------------------
        // The backend environment this game talks to, e.g. "development"
        string EnvironmentName { get; }

        bool IsSignedIn { get; }

        // Empty string while not signed in
        string PlayerId { get; }

        // Empty string while the player is anonymous
        string Username { get; }

        bool HasAccount { get; }

        //---------------------------Signing In-------------------------------
        // Starts the backend and signs the player in anonymously. Returns true if signed in.
        Task<bool> StartAsync();

        // Attaches a username and password to the current player. The Player ID and the progress stay.
        Task<AccountResult> CreateAccountAsync(string username, string password);

        // Switches to an existing account. On failure the phone stays signed in as the player it had.
        Task<AccountResult> SignInAsync(string username, string password);
    }
}