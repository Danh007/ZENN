/* 
    IHapticsService: short vibration feedback. Game code names the moment, not the Android effect. 
*/
namespace ZENN.Core
{
    public enum Haptic { Tap, Collect, Win }

    public interface IHapticsService
    {
        void Play(Haptic kind);
    }
}