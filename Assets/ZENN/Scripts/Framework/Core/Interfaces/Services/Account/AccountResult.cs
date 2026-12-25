/*
    AccountResult: the answer to "create account" or "sign in".
    Either it worked, or it failed with a message that is safe to show to the player on screen.

    Terms
    - Message: empty when Ok is true. When Ok is false it is already worded for the player (for example
      "Invalid username or password."), so the UI can put it straight into a label.
*/
namespace ZENN.Core
{
    public readonly struct AccountResult
    {
        //=============================================================================================
        // Class Variables
        //=============================================================================================
        //---------------------------Public API-------------------------------
        public readonly bool Ok;
        public readonly string Message;

        //=============================================================================================
        // Constructor
        //=============================================================================================
        private AccountResult(bool ok, string message)
        {
            Ok = ok;
            Message = message;
        }

        //=============================================================================================
        // Custom Methods
        //=============================================================================================

        //---------------------------Creating Results-------------------------------
        public static AccountResult Succeeded()
            => new AccountResult(true, string.Empty);

        public static AccountResult Failed(string message)
            => new AccountResult(false, message);
    }
}
