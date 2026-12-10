using UnityEngine;
using UnityEngine.UI;

/*
    DebugWipeSaveButton: a test button that makes the phone forget everything, like Settings > Apps > Clear storage.
    Put it on a UI Button on the Home screen. One tap erases this install's saved data and the saved sign-in,
    then closes the game. The next launch is a brand-new player on level 1, which is exactly the "clear storage"
    test. The cloud save of the old player is not touched: it stays in the Dashboard.

    Terms
    - Wipe: PlayerPrefs.DeleteAll(). PlayerPrefs holds both the game's saved data and Unity's saved sign-in, so
      this is a full "new install" for the game. Never call it in real game code: it signs the player out.
    - Release build: a build without "Development Build" ticked. By default the button hides itself there, so
      it can never reach players. Untick "Hide In Release Builds" to use it in a normal build.
    - Quitting right after: the game's services still hold the old values in memory, so playing on after a wipe
      would write them back. Closing is what makes the wipe real. If the old values seem to come back, swipe
      the game away from the recent apps list first, then open it again.
*/
namespace ZENN.Systems
{
    [RequireComponent(typeof(Button))]
    public class DebugWipeSaveButton : MonoBehaviour
    {
        //=============================================================================================
        // Class Variables
        //=============================================================================================
        //---------------------------Inspector Configuration------------------------------
        [Tooltip("Hide this button in builds that are not Development Builds.")]
        [SerializeField] private bool hideInReleaseBuilds = true;

        //=============================================================================================
        // Unity Lifecycle Methods
        //=============================================================================================
        private void Awake()
        {
            if (hideInReleaseBuilds && !Debug.isDebugBuild)
            {
                gameObject.SetActive(false);
                return;
            }

            GetComponent<Button>().onClick.AddListener(WipeAndQuit);
        }

        private void OnDestroy()
        {
            if (TryGetComponent(out Button button))
            {
                button.onClick.RemoveListener(WipeAndQuit);
            }
        }

        //=============================================================================================
        // Custom Methods
        //=============================================================================================

        //---------------------------Wiping-------------------------------
        private void WipeAndQuit()
        {
            // No push on the way out: the local save is about to be erased, and an empty push must not reach the cloud
            Services.Sync = null;

            PlayerPrefs.DeleteAll();
            PlayerPrefs.Save();

            Debug.Log("DebugWipeSaveButton: local data wiped. Closing the game.");
            QuitGame();
        }

        private static void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
