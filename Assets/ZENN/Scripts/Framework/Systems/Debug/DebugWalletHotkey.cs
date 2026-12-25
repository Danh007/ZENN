/*
 * DebugWalletHotkey: Editor-only keyboard shortcuts for testing the wallet
 * In practice: press F10 in Play mode to add 10 coins, or F9 to reset the balance to 0, without playing through a level.
 * Used by: Bootstrap (adds it at startup, Editor only)
 * Depends on: Services.Wallet, Unity Input System (Keyboard)
 * Notes:
 * - Compiled out of builds (#if UNITY_EDITOR). Bootstrap guards its AddComponent the same way.
 * - Only touches the wallet. It does not reset skins or level progress.
 */
using UnityEngine;
using UnityEngine.InputSystem;

#if UNITY_EDITOR
namespace ZENN.Systems
{
    public class DebugWalletHotkey : MonoBehaviour
    {
        [SerializeField] private Key resetKey = Key.F9;
        [SerializeField] private Key addTestCoinsKey = Key.F10;
        [SerializeField] private int testCoinAmount = 10;

        private void Update()
        {
            if (Services.Wallet == null) return;

            var keyboard = Keyboard.current;
            if (keyboard == null) return;

            if (keyboard[resetKey].wasPressedThisFrame)
            {
                Services.Wallet.SetCoins(0);
                Debug.Log("[Debug] Wallet reset to 0.");
            }

            if (keyboard[addTestCoinsKey].wasPressedThisFrame)
            {
                Services.Wallet.AddCoins(testCoinAmount);
                Debug.Log($"[Debug] Added {testCoinAmount} coins. Total: {Services.Wallet.Coins}");
            }
        }
    }
}
#endif