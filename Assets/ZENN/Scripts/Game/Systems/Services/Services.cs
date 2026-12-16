using ZENN.Core;

/*
    Services: the single access point to every game service.
    Any script can read Services.Wallet or Services.Save without knowing which class sits behind it.
    Bootstrap fills each slot once at startup.

    Terms
    - Slot: one static property per service. Every slot is null until Bootstrap has run (PlayFromBootstrap makes
      every Editor Play start from Bootstrap so this doesn't happen). Not a dependency-injection container:
      there is exactly one of each service for the life of the app.
    - Account: available as soon as Bootstrap creates it, but it only reports a player after sign-in finishes.
      Check IsSignedIn.
    - Save and Sync: the same object (CloudSaveService) seen through two interfaces. Save is what the game
      writes to; Sync is the cloud side (pull and push).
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