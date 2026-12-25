using System.Threading.Tasks;
using UnityEngine;
using Unity.Services.Core;
using UnityEngine.UnityConsent;
using ZENN.Core;

/*
    Bootstrap: builds the game's services in the right order, then opens the first scene.
    You press Play (or open the app). Bootstrap signs the player in if there is a network, brings their cloud
    save down onto the phone, fetches the Remote Config values, builds the settings, wallet, skin and scene
    services on top of that, and only then loads Home. Every other scene can assume Services is ready.
    PlayFromBootstrap starts every Editor Play here; in a build it must be the first scene in Build Settings.

    Terms
    - Startup order: sign in, then pull the cloud save and fetch Remote Config (side by side, so a slow network
      costs one timeout, not two), then build Settings, Wallet and Skins. Those read the save and the config in
      Load(), so building them earlier would load stale data, hand out starting coins again on a reinstalled
      phone, or use the wrong starting coins.
    - Offline is normal: if sign-in, the pull or the fetch fails or times out, startup continues on the local
      save and the asset values. Changes are sent to the cloud at later checkpoints.
    - Services.Save: the CloudSaveService wrapper around PlayerPrefsSaveService, never PlayerPrefs directly.
      SettingsService.SettingsKey is local-only, so settings stay on the device.
    - Single instance: only one Bootstrap survives (DontDestroyOnLoad); a duplicate destroys itself first.
*/
namespace ZENN.Systems
{
    public class Bootstrap : MonoBehaviour
    {
        //=============================================================================================
        // Class Variables
        //=============================================================================================
        //---------------------------Constants-------------------------------
        // Must match the environment name in the Unity Dashboard exactly. Switch to "production" before a store release.
        private const string UgsEnvironment = "development";
        //---------------------------Inspector Configuration------------------------------
        [Header("Configs & Content")]
        [SerializeField] private EconomyConfig economyConfig;
        [SerializeField] private SkinCatalog skinCatalog;

        [Header("Startup & Performance")]
        [SerializeField] private string firstSceneName = "Home";
        [SerializeField] private int targetFPS = 60;
        [SerializeField] private PersistentSceneService sceneService;

        //=============================================================================================
        // Unity Lifecycle Methods
        //=============================================================================================
        // async void is required here: Unity calls Awake and ignores a returned Task.
        // The duplicate check runs before the first await, so it still happens at Awake time.
        private async void Awake()
        {
            if (!EnsureSingleInstance())
            {
                return;
            }

            ConfigureFrameRate();
            await StartupAsync();
        }

        //=============================================================================================
        // Custom Methods
        //=============================================================================================

        //---------------------------Startup-------------------------------
        private async Task StartupAsync()
        {
            await InitializeServicesAsync();

            // Play mode was stopped, or this object was destroyed, while waiting for the network
            if (this == null)
            {
                return;
            }

            Debug.Log("Bootstrap: services ready");
            Services.Analytics?.GameStarted();
            OpenFirstScene();
        }

        private void OpenFirstScene()
        {
            if (string.IsNullOrWhiteSpace(firstSceneName))
            {
                Debug.LogError("Bootstrap: firstSceneName is empty. Cannot load initial scene.", this);
                return;
            }

            Services.Scenes.LoadScene(firstSceneName);
        }

        //---------------------------Setup-------------------------------
        private bool EnsureSingleInstance()
        {
            var existing = FindObjectsByType<Bootstrap>();
            if (existing.Length > 1)
            {
                Destroy(gameObject);
                return false;
            }

            DontDestroyOnLoad(gameObject);
            return true;
        }

        private void ConfigureFrameRate()
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = targetFPS;
        }

        //---------------------------Building the Services-------------------------------
        // Analytics needs Unity services initialized, but not a signed-in player
        private static void BuildAnalyticsService()
        {
            if (UnityServices.State != ServicesInitializationState.Initialized)
            {
                Debug.LogWarning("Bootstrap: Unity services did not start. Analytics is off.");
                return;
            }

            // Development only: this becomes the player's choice later
            ConsentState consent = EndUserConsent.GetConsentState();  // read the current answers
            consent.AnalyticsIntent = ConsentStatus.Granted;          // change only the analytics one
            EndUserConsent.SetConsentState(consent);                  // hand them back to Unity
            Services.Analytics = new UgsAnalytics();                  // create your sender
        }
        private async Task InitializeServicesAsync()
        {
            ISaveService localSave = new PlayerPrefsSaveService();

            // Assets first: this answer is always usable, even if nothing below succeeds
            Services.Config = new ScriptableObjectConfigService(economyConfig);

            bool online = await SignInAsync();

            if (this == null)
            {
                return;
            }

            BuildAnalyticsService();

            CloudSaveService cloudSave = BuildSaveService(localSave);

            if (online)
            {
                await PullSaveAndFetchConfigAsync(cloudSave);

                if (this == null)
                {
                    return;
                }
            }

            BuildGameServices();
            BuildSceneService();
            StartCloudSyncing();
            AddEditorTools();
        }

        // Fails quietly when offline: the game continues on the local save
        private async Task<bool> SignInAsync()
        {
            Services.Account = new UgsAccountService(UgsEnvironment);
            bool online = await Services.Account.StartAsync();

            Debug.Log(online
                ? $"Bootstrap: signed in as {Services.Account.PlayerId}"
                : "Bootstrap: no sign-in, continuing with the local save");

            return online;
        }

        // The game's save: local first, cloud second. Settings stay on this device.
        private static CloudSaveService BuildSaveService(ISaveService localSave)
        {
            var cloudSave = new CloudSaveService(
                localSave,
                Services.Account,
                new[] { SettingsService.SettingsKey });

            Services.Save = cloudSave;
            Services.Sync = cloudSave;
            return cloudSave;
        }

        // Must finish BEFORE any service below calls Load()
        private async Task PullSaveAndFetchConfigAsync(CloudSaveService cloudSave)
        {
            var remoteConfig = new UgsRemoteConfigService(Services.Config, Services.Account);

            // Both requests start before either is awaited, so a slow network costs one timeout, not two
            Task<bool> pullTask = cloudSave.PullAsync();
            Task<bool> fetchTask = remoteConfig.FetchAsync();

            bool pulled = await pullTask;
            bool fetched = await fetchTask;

            if (this == null)
            {
                return;
            }

            if (!pulled)
            {
                Debug.LogWarning($"Bootstrap: cloud pull did not complete ({cloudSave.LastError}). Continuing with the local save.");
            }

            // Only a successful fetch replaces the asset-only config that Wallet and Skins would otherwise use
            if (fetched)
            {
                Services.Config = remoteConfig;
                Services.Analytics?.ConfigAssigned(remoteConfig.AssignmentId, remoteConfig.CoinValue);
            }
            else
            {
                Debug.LogWarning("Bootstrap: Remote Config fetch did not complete. Using the values from the game's assets.");
            }
        }

        // Services that read saved data and config in Load()
        private void BuildGameServices()
        {
            Services.Settings = RegisterService(new SettingsService(Services.Save));
            Services.Wallet = RegisterService(new WalletService(Services.Save, Services.Config));
            Services.Skins = RegisterService(new SkinService(Services.Save, Services.Wallet, Services.Config, skinCatalog));
        }

        private void BuildSceneService()
        {
            if (sceneService == null)
            {
                sceneService = GetComponentInChildren<PersistentSceneService>(true);
            }

            if (sceneService == null)
            {
                Debug.LogWarning("Bootstrap: sceneService reference missing; creating fallback PersistentSceneService.", this);
                sceneService = gameObject.AddComponent<PersistentSceneService>();
            }

            Services.Scenes = sceneService;
        }

        // Checkpoint pushes, one right after every purchase, and one now for changes left over from an offline session
        private void StartCloudSyncing()
        {
            if (!TryGetComponent(out CloudSyncTrigger syncTrigger))
            {
                syncTrigger = gameObject.AddComponent<CloudSyncTrigger>();
            }

            // A purchase is a checkpoint: send it now. Waiting for the app to be paused can be too late,
            // because the phone may freeze the game before the request finishes.
            Services.Skins.OnOwnedSkinsChanged += syncTrigger.RequestPush;

            syncTrigger.RequestPush();
        }

        private void AddEditorTools()
        {
#if UNITY_EDITOR
            if (GetComponent<DebugWalletHotkey>() == null)
            {
                gameObject.AddComponent<DebugWalletHotkey>();
            }
#endif
        }

        private static T RegisterService<T>(T service) where T : class
        {
            if (service is ILoadable loadable)
            {
                loadable.Load();
            }

            return service;
        }
    }
}