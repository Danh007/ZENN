namespace ZENN.Core
{
    public interface ISceneService
    {
        bool IsLoading { get; }
        void LoadScene(string sceneName);
    }
}