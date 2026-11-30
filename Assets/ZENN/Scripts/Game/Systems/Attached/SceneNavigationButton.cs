using UnityEngine;
using UnityEngine.UI;
using ZENN.Systems;

public class SceneNavigationButton : MonoBehaviour
{
    [SerializeField] private string sceneName;
    [SerializeField] private Button button;

    private void Reset()
    {
        button = GetComponent<Button>();
    }

    private void Awake()
    {
        if (button == null)
        {
            button = GetComponent<Button>();
        }
    }

    private void OnEnable()
    {
        if (button != null)
        {
            button.onClick.AddListener(HandleClick);
        }
    }

    private void OnDisable()
    {
        if (button != null)
        {
            button.onClick.RemoveListener(HandleClick);
        }
    }

    private void HandleClick()
    {
        if (string.IsNullOrWhiteSpace(sceneName))
        {
            Debug.LogWarning($"[SceneNavigationButton] sceneName is empty on '{name}'.", this);
            return;
        }

        if (Services.Scenes == null)
        {
            Debug.LogError("[SceneNavigationButton] Services.Scenes is not initialized. Did you start from Bootstrap?", this);
            return;
        }

        Services.Scenes.LoadScene(sceneName);
    }
}