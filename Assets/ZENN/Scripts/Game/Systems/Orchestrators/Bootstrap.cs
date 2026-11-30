using UnityEngine;
using ZENN.Core;

namespace ZENN.Systems
{
    public class Bootstrap : MonoBehaviour
    {
        [Header("Configs & Content")]
        [SerializeField] private EconomyConfig economyConfig;
        [SerializeField] private SkinCatalog skinCatalog;

        [Header("Startup & Performance")]
        [SerializeField] private string firstSceneName = "Home";
        [SerializeField] private int targetFPS = 60;
        [SerializeField] private PersistentSceneService sceneService;

        private void Awake()
        {
            if (!EnsureSingleInstance())
            {
                return;
            }

            ConfigureFrameRate();
            InitializeServices();

            Debug.Log("Bootstrap: services ready");

            if (string.IsNullOrWhiteSpace(firstSceneName))
            {
                Debug.LogError("Bootstrap: firstSceneName is empty. Cannot load initial scene.", this);
                return;
            }

            Services.Scenes.LoadScene(firstSceneName);
        }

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

        private void InitializeServices()
        {
            Services.Save = new PlayerPrefsSaveService();
            Services.Config = new ScriptableObjectConfigService(economyConfig);

            Services.Settings = RegisterService(new SettingsService(Services.Save));
            Services.Wallet = RegisterService(new WalletService(Services.Save, Services.Config));
            Services.Skins = RegisterService(new SkinService(Services.Save, Services.Wallet, Services.Config, skinCatalog));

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