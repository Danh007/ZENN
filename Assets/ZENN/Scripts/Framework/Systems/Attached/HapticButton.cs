/* 
    HapticButton: add to any UI Button for a tick when pressed. 
*/
using UnityEngine;
using UnityEngine.UI;
using ZENN.Core;

namespace ZENN.Systems
{
    [RequireComponent(typeof(Button))]
    public class HapticButton : MonoBehaviour
    {
        private void OnEnable() => GetComponent<Button>().onClick.AddListener(Tick);
        private void OnDisable() => GetComponent<Button>().onClick.RemoveListener(Tick);
        private void Tick() => Services.Haptics?.Play(Haptic.Tap);
    }
}