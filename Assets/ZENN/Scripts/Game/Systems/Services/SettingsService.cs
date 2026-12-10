using System;
using UnityEngine;
using ZENN.Core;

/*
    SettingsService: holds the player's game settings (for now VSync), applies them to Unity and saves every change.
    The player turns VSync on in the Settings screen; it takes effect immediately and is still on after a restart.

    Terms
    - Local-only: saved as one JSON blob under SettingsKey, which Bootstrap marks local-only. Settings stay on this
      device and never go to the cloud: they are per device, not per account.
    - Defaults: Load starts from GameSettingsData.Default and overwrites only the fields found in the saved JSON,
      so a setting added later gets its default for existing saves.
*/
namespace ZENN.Systems
{
    public class SettingsService : ISettingsService, ILoadable
    {
        //=============================================================================================
        // Class Variables
        //=============================================================================================
        //---------------------------Constants-------------------------------
        public const string SettingsKey = "settings.data";

        //---------------------------Dependencies-------------------------------
        private readonly ISaveService _save;

        //---------------------------Public API-------------------------------
        public GameSettingsData Current { get; private set; }

        //=============================================================================================
        // Constructor
        //=============================================================================================
        public SettingsService(ISaveService save)
        {
            _save = save ?? throw new ArgumentNullException(nameof(save));
        }

        //=============================================================================================
        // Custom Methods
        //=============================================================================================

        //---------------------------Loading-------------------------------
        public void Load()
        {
            Current = ReadSavedSettings();
            ApplyToUnity(Current);
        }

        private GameSettingsData ReadSavedSettings()
        {
            GameSettingsData settings = GameSettingsData.Default;
            string json = _save.GetString(SettingsKey);

            if (string.IsNullOrEmpty(json))
            {
                return settings;
            }

            try
            {
                // FromJsonOverwrite needs a reference, so the struct is boxed first
                object boxed = settings;
                JsonUtility.FromJsonOverwrite(json, boxed);
                return (GameSettingsData)boxed;
            }
            catch (ArgumentException)
            {
                // Unreadable saved settings: start from the defaults
                Debug.LogWarning("SettingsService: saved settings could not be read. Using the defaults.");
                return GameSettingsData.Default;
            }
        }

        //---------------------------Changing Settings-------------------------------
        public void Apply(GameSettingsData data)
        {
            Current = data;
            ApplyToUnity(data);
            _save.SetString(SettingsKey, JsonUtility.ToJson(data));
        }

        private void ApplyToUnity(GameSettingsData data)
        {
            QualitySettings.vSyncCount = data.VSync ? 1 : 0;
        }
    }
}