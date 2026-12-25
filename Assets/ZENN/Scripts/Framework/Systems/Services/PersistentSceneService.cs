using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using ZENN.Core;

namespace ZENN.Systems
{
    public class PersistentSceneService : MonoBehaviour, ISceneService
    {
        private static readonly Color GrayColor = new Color(0.5f, 0.5f, 0.5f, 1f);
        private static readonly Color WhiteColor = Color.white;

        [SerializeField] private CanvasGroup overlayGroup;
        [SerializeField] private UnityEngine.UI.Image overlayImage;
        [SerializeField] private float fadeDuration = 0.25f;
        [SerializeField] private float pulseSpeed = 6f;

        public bool IsLoading { get; private set; }

        private void Awake()
        {
            if (FindObjectsByType<PersistentSceneService>().Length > 1)
            {
                Destroy(gameObject);
                return;
            }

            DontDestroyOnLoad(gameObject);

            if (overlayGroup != null)
            {
                overlayGroup.alpha = 0f;
                overlayGroup.blocksRaycasts = false;
                overlayGroup.interactable = false;
            }

            if (overlayImage != null)
            {
                overlayImage.color = GrayColor;
            }
        }

        public void LoadScene(string sceneName)
        {
            if (IsLoading || string.IsNullOrWhiteSpace(sceneName))
            {
                return;
            }

            StartCoroutine(TransitionRoutine(sceneName));
        }

        private IEnumerator TransitionRoutine(string sceneName)
        {
            IsLoading = true;

            if (overlayGroup != null)
            {
                overlayGroup.blocksRaycasts = true;
            }

            if (overlayImage != null)
            {
                overlayImage.color = GrayColor;
            }

            // 1. Slowly fade to gray
            float elapsed = 0f;
            while (elapsed < fadeDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                if (overlayGroup != null)
                {
                    overlayGroup.alpha = Mathf.Clamp01(elapsed / fadeDuration);
                }
                yield return null;
            }
            if (overlayGroup != null)
            {
                overlayGroup.alpha = 1f;
            }

            // 2. Load asynchronously while pulsing between gray and white
            AsyncOperation asyncLoad = SceneManager.LoadSceneAsync(sceneName);
            if (asyncLoad != null)
            {
                float pulsePhase = 0f;
                while (!asyncLoad.isDone)
                {
                    pulsePhase += Time.unscaledDeltaTime * pulseSpeed;
                    float t = 0.5f * (1f - Mathf.Cos(pulsePhase)); // smooth gray <-> white oscillation
                    if (overlayImage != null)
                    {
                        overlayImage.color = Color.Lerp(GrayColor, WhiteColor, t);
                    }
                    yield return null;
                }
            }

            // 3. Settle to gray and fade into the new scene
            if (overlayImage != null)
            {
                overlayImage.color = GrayColor;
            }

            elapsed = 0f;
            while (elapsed < fadeDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                if (overlayGroup != null)
                {
                    overlayGroup.alpha = 1f - Mathf.Clamp01(elapsed / fadeDuration);
                }
                yield return null;
            }

            if (overlayGroup != null)
            {
                overlayGroup.alpha = 0f;
                overlayGroup.blocksRaycasts = false;
            }

            IsLoading = false;
        }
    }
}