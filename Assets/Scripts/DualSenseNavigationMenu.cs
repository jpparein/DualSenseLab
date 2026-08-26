using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

#if UNITY_EDITOR
using UnityEditor;
#endif

public sealed class DualSenseNavigationMenu : MonoBehaviour
{
    public enum NavigationAction
    {
        ChargerScene,
        OuvrirAdresseWeb,
        RechargerScene,
        FermerMenu,
        QuitterApplication
    }

    [Serializable]
    public sealed class NavigationEntry
    {
        [SerializeField] private string label = "NOUVEAU BOUTON";
        [SerializeField] private Button button;
        [SerializeField] private NavigationAction action;
        [SerializeField] private string sceneName;
        [SerializeField] private string webAddress;

#if UNITY_EDITOR
        [SerializeField] private SceneAsset sceneAsset;
#endif

        public string Label => label;
        public Button Button => button;
        public NavigationAction Action => action;
        public string SceneName => sceneName;
        public string WebAddress => webAddress;

#if UNITY_EDITOR
        public void SynchroniserDansInspector()
        {
            if (sceneAsset != null)
                sceneName = sceneAsset.name;

            if (button == null || string.IsNullOrWhiteSpace(label)) return;
            Text text = button.GetComponentInChildren<Text>(true);
            if (text != null && text.text != label) text.text = label;
        }
#endif
    }

    [Header("Interface")]
    [SerializeField] private Button hamburgerButton;
    [SerializeField] private RectTransform menuPanel;
    [SerializeField] private CanvasGroup menuCanvasGroup;

    [Header("Boutons du menu")]
    [SerializeField] private List<NavigationEntry> entries = new List<NavigationEntry>();

    [Header("Animation")]
    [SerializeField, Min(1f)] private float transitionSpeed = 16f;

    // Références historiques : elles servent uniquement à convertir la scène existante sans la reconstruire.
    [SerializeField, HideInInspector] private Button calibrationButton;
    [SerializeField, HideInInspector] private Button testGameButton;
    [SerializeField, HideInInspector] private Button donationButton;
    [SerializeField, HideInInspector] private Button aboutButton;
    [SerializeField, HideInInspector] private Button quitButton;
    [SerializeField, HideInInspector] private int editorSetupVersion;

    private readonly List<(Button button, UnityAction action)> runtimeListeners =
        new List<(Button button, UnityAction action)>();

    private bool isOpen;

    private void Awake()
    {
        isOpen = false;
        ApplyVisualState(true);
    }

    private void OnEnable()
    {
        if (hamburgerButton != null) hamburgerButton.onClick.AddListener(ToggleMenu);

        runtimeListeners.Clear();
        foreach (NavigationEntry entry in entries)
        {
            if (entry == null || entry.Button == null) continue;
            NavigationEntry capturedEntry = entry;
            UnityAction listener = () => Execute(capturedEntry);
            entry.Button.onClick.AddListener(listener);
            runtimeListeners.Add((entry.Button, listener));
        }
    }

    private void OnDisable()
    {
        if (hamburgerButton != null) hamburgerButton.onClick.RemoveListener(ToggleMenu);
        foreach ((Button button, UnityAction action) listener in runtimeListeners)
        {
            if (listener.button != null) listener.button.onClick.RemoveListener(listener.action);
        }
        runtimeListeners.Clear();
    }

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame && isOpen)
            CloseMenu();

        ApplyVisualState(false);
    }

    public void ToggleMenu()
    {
        isOpen = !isOpen;
        UpdateInteraction();
    }

    public void CloseMenu()
    {
        isOpen = false;
        UpdateInteraction();
    }

    public void QuitApplication()
    {
#if UNITY_EDITOR
        EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    public void Reload()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private void Execute(NavigationEntry entry)
    {
        switch (entry.Action)
        {
            case NavigationAction.ChargerScene:
                OpenScene(entry.SceneName);
                break;
            case NavigationAction.OuvrirAdresseWeb:
                if (!string.IsNullOrWhiteSpace(entry.WebAddress)) Application.OpenURL(entry.WebAddress);
                CloseMenu();
                break;
            case NavigationAction.RechargerScene:
                Reload();
                break;
            case NavigationAction.FermerMenu:
                CloseMenu();
                break;
            case NavigationAction.QuitterApplication:
                QuitApplication();
                break;
        }
    }

    private void OpenScene(string sceneName)
    {
        if (string.IsNullOrWhiteSpace(sceneName))
        {
            CloseMenu();
            return;
        }

        if (Application.CanStreamedLevelBeLoaded(sceneName))
            SceneManager.LoadScene(sceneName);
        else
            Debug.Log($"Scène non configurée dans le build : {sceneName}", this);

        CloseMenu();
    }

    private void ApplyVisualState(bool instant)
    {
        if (menuCanvasGroup == null || menuPanel == null) return;

        float targetAlpha = isOpen ? 1f : 0f;
        float targetScale = isOpen ? 1f : .96f;
        if (instant)
        {
            menuCanvasGroup.alpha = targetAlpha;
            menuPanel.localScale = Vector3.one * targetScale;
        }
        else
        {
            float blend = 1f - Mathf.Exp(-transitionSpeed * Time.unscaledDeltaTime);
            menuCanvasGroup.alpha = Mathf.Lerp(menuCanvasGroup.alpha, targetAlpha, blend);
            menuPanel.localScale = Vector3.Lerp(menuPanel.localScale, Vector3.one * targetScale, blend);
        }

        UpdateInteraction();
    }

    private void UpdateInteraction()
    {
        if (menuCanvasGroup == null) return;
        menuCanvasGroup.interactable = isOpen;
        menuCanvasGroup.blocksRaycasts = isOpen;
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        foreach (NavigationEntry entry in entries)
            entry?.SynchroniserDansInspector();
    }
#endif
}
