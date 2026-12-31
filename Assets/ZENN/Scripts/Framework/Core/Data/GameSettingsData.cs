/*
 * GameSettingsData: the player's settings on this device, never synced.
 * - Saved as JSON by SettingsService.
 * - Defaults live in Default; a setting missing from an old save gets its default.
 */
namespace ZENN.Core
{
    [System.Serializable]
    public struct GameSettingsData
    {

        //---------------------------Settings-------------------------------
        public bool VSync;
        public bool RemindersOn;
        public bool Vibration;

        public long AskAgainAfter;

        //---------------------------Defaults-------------------------------
        public static GameSettingsData Default => new GameSettingsData
        {
            VSync = false,
            RemindersOn = false,
            AskAgainAfter = 0,
            Vibration = true
        };
    }
}