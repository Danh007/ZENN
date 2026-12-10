/*
 * CloudSyncTrigger: starts a cloud push at the moments that matter
 * In practice: the player finishes a level and goes back to Home, or switches to another app. At that moment this component asks the sync service to send whatever changed to the cloud, without the player waiting for it.
 * Used by: Bootstrap (adds it to its own persistent object and requests the first push)
 * Depends on: Services.Sync (ICloudSyncService)
 * Notes:
 * - Checkpoints: app paused (backgrounded), app quit, any scene unloading, and once at startup from Bootstrap. Never per coin or per frame.
 * - It only starts the push and does not wait. On pause the OS may freeze the app right after, so an unfinished push is normal: the local save is already written and the changed keys stay pending for the next checkpoint.
 * - A push that throws is caught and logged here, so a sync problem can never reach the player.
 * - Which scene unloads is irrelevant. The sync service flushes unsaved state first (BeforePush), then sends one complete push.
 */
using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ZENN.Systems
{
    public class CloudSyncTrigger : MonoBehaviour
    {
        private void OnEnable()
        {
            SceneManager.sceneUnloaded += HandleSceneUnloaded;
        }

        private void OnDisable()
        {
            SceneManager.sceneUnloaded -= HandleSceneUnloaded;
        }

        private void OnApplicationPause(bool paused)
        {
            // Mobile: backgrounding is the last reliable moment before the app can be killed
            if (paused)
            {
                RequestPush();
            }
        }

        private void OnApplicationQuit()
        {
            RequestPush();
        }

        private void HandleSceneUnloaded(Scene scene)
        {
            RequestPush();
        }

        public void RequestPush()
        {
            // Started and not awaited on purpose; the wrapper catches everything
            _ = PushSafelyAsync();
        }

        private static async Task PushSafelyAsync()
        {
            try
            {
                if (Services.Sync != null)
                {
                    await Services.Sync.PushAsync();
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning($"CloudSyncTrigger: push failed. {e.GetType().Name}: {e.Message}");
            }
        }
    }
}
