/*
 * PlayFromBootstrap: makes every Play press in the Editor start from the Bootstrap scene
 * In practice: you are editing a level and press Play; the game boots through Bootstrap first (so Services exist), loads the first scene, and when you stop, Unity reopens the level you were editing.
 * Used by: runs automatically when the Editor loads or recompiles (no other code calls it)
 * Depends on: the scene at Assets/ZENN/Scenes/Bootstrap.unity
 * Notes:
 * - Play always lands on the scene Bootstrap loads (firstSceneName), not on the scene you are editing.
 * - If the Bootstrap scene is moved or renamed, the path below stops matching and Play goes back to the open scene, without Services. A warning is logged in that case.
 * - Editor only; it does not affect builds. In a build, Bootstrap must be the first scene in Build Settings.
 */
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ZENN.Editor
{
    [InitializeOnLoad] // runs when Unity loads or recompiles
    static class PlayFromBootstrap
    {
        private const string BootstrapScenePath = "Assets/ZENN/Scenes/Bootstrap.unity";

        static PlayFromBootstrap()
        {
            var bootstrapScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(BootstrapScenePath);

            if (bootstrapScene == null)
            {
                Debug.LogWarning($"PlayFromBootstrap: no scene at '{BootstrapScenePath}'. Play will start from the open scene, without Services.");
            }

            // Every Play starts here. When you stop, Unity reopens the scene you were editing.
            EditorSceneManager.playModeStartScene = bootstrapScene;
        }
    }
}