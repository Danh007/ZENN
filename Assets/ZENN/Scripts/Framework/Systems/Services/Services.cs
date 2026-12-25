using ZENN.Core;
/*
    Services: static access to the game's services. Bootstrap fills each slot.
    - A slot is null until then. PlayFromBootstrap makes Editor Play start from Bootstrap.
    - Account can exist before sign-in finishes, so check IsSignedIn.
    - Save and Sync are the same CloudSaveService.
*/
namespace ZENN.Systems
{
    public static class Services
    {
        //=============================================================================================
        // Class Variables
        //=============================================================================================
        //---------------------------Service Slots-------------------------------
        public static ISaveService Save { get; set; }
        public static ICloudSyncService Sync { get; set; }
        public static IAccountService Account { get; set; }
        public static ISettingsService Settings { get; set; }
        public static IWalletService Wallet { get; set; }
        public static ISkinService Skins { get; set; }
        public static IConfigService Config { get; set; }
        public static ISceneService Scenes { get; set; }
        public static IAnalyticsService Analytics { get; set; }
        public static IAdsService Ads { get; set; }

        //=============================================================================================
        // Custom Methods
        //=============================================================================================

        //---------------------------Reloading-------------------------------
        // Wallet and Skins keep their values in memory. After the saved data changed underneath them
        // (the player switched account and the cloud save replaced the local one), they must read it again.
        // Settings are not reloaded: they are local-only and never change with the account.
        public static void ReloadSavedData()
        {
            if (Wallet is ILoadable wallet)
            {
                wallet.Load();
            }

            if (Skins is ILoadable skins)
            {
                skins.Load();
            }
        }
    }
}