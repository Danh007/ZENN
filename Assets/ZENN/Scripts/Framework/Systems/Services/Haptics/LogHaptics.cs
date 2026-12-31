/* 
    LogHaptics: Editor stand-in. Logs every haptic moment. 
*/
using UnityEngine;
using ZENN.Core;

namespace ZENN.Systems
{
    public class LogHaptics : IHapticsService
    {
        public void Play(Haptic kind) => Debug.Log($"Haptic: {kind}");
    }
}