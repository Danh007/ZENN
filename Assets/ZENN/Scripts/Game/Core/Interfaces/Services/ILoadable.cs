/*
 * ILoadable
 * Startup hook for services that read saved data after being created.
 * Bootstrap calls Load() once, right after construction.
 */
namespace ZENN.Core
{
    public interface ILoadable
    {
        void Load();
    }
}