/*
 * LevelProgressKeys: save key naming shared by LevelStateManager (writes) and ProgressScore (reads).Bootstrap.BuildSaveService
 */
namespace ZENN.Core
{
    public static class LevelProgressKeys
    {
        public const string SaveKeyPrefix = "level_state_";
        public const string CoinsLeftKey = "reminder.coinsLeft";
    }
}