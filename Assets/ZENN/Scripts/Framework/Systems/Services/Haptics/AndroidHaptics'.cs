/*
 * AndroidHaptics: plays Android's predefined VibrationEffects through JNI.
 * - Silent when Vibration is off in Settings.
 * - Needs the VIBRATE permission.
 */
#if UNITY_ANDROID
using UnityEngine;
using UnityEngine.Android;
using ZENN.Core;

namespace ZENN.Systems
{
    public class AndroidHaptics : IHapticsService
    {
        //---------------------------Java Objects, looked up once-------------------------------
        private readonly AndroidJavaObject vibrator;
        private readonly AndroidJavaClass effects;

        //---------------------------Constructor-------------------------------
        public AndroidHaptics()
        {
            vibrator = AndroidApplication.currentActivity.Call<AndroidJavaObject>("getSystemService", "vibrator");
            effects = new AndroidJavaClass("android.os.VibrationEffect");
        }

        //---------------------------Playing-------------------------------
        public void Play(Haptic kind)
        {
            if (!Services.Settings.Current.Vibration) return;

            string name = kind switch
            {
                Haptic.Tap => "EFFECT_TICK",
                Haptic.Win => "EFFECT_HEAVY_CLICK",
                _ => "EFFECT_CLICK",
            };

            try
            {
                using var effect = effects.CallStatic<AndroidJavaObject>("createPredefined", effects.GetStatic<int>(name));
                vibrator.Call("vibrate", effect);
            }
            catch (AndroidJavaException e)
            {
                // Feedback only: a failure must never break gameplay
                Debug.LogWarning($"AndroidHaptics: {e.Message}");
            }
        }
    }
}
#endif