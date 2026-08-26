using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class DualSenseAboutController : MonoBehaviour
{
    [Header("Générique")]
    [SerializeField] private RectTransform creditsContent;
    [SerializeField] private CanvasGroup creditsGroup;
    [SerializeField, Min(1f)] private float scrollSpeed = 24f;
    [SerializeField, Min(100f)] private float loopDistance = 1980f;
    [SerializeField, Min(10f)] private float fadeDistance = 90f;

    [Header("Fond animé")]
    [SerializeField] private RectTransform[] backgroundShapes;
    [SerializeField, Min(0f)] private float backgroundAmplitude = 18f;
    [SerializeField, Min(0f)] private float backgroundSpeed = .22f;

    private Vector2 creditsOrigin;
    private Vector2[] shapeOrigins;
    private float scrollPosition;
    private float effectiveLoopDistance;

    private void Awake()
    {
        Canvas.ForceUpdateCanvases();
        if (creditsContent != null)
        {
            creditsOrigin = creditsContent.anchoredPosition;
            effectiveLoopDistance = Mathf.Max(loopDistance, creditsContent.rect.height);
        }

        shapeOrigins = new Vector2[backgroundShapes != null ? backgroundShapes.Length : 0];
        for (int i = 0; i < shapeOrigins.Length; i++)
            if (backgroundShapes[i] != null)
                shapeOrigins[i] = backgroundShapes[i].anchoredPosition;
    }

    private void Update()
    {
        AnimateCredits();
        AnimateBackground();

        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame ||
            Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame)
            ReturnToTester();
    }

    private void AnimateCredits()
    {
        if (creditsContent == null)
            return;

        float manual = 0f;
        if (Mouse.current != null)
            manual += Mouse.current.scroll.ReadValue().y * .16f;
        if (Gamepad.current != null)
            manual += Gamepad.current.rightStick.ReadValue().y * 150f * Time.unscaledDeltaTime;

        scrollPosition = Mathf.Repeat(
            scrollPosition + scrollSpeed * Time.unscaledDeltaTime + manual,
            effectiveLoopDistance);
        creditsContent.anchoredPosition = creditsOrigin + Vector2.up * scrollPosition;

        if (creditsGroup != null)
        {
            float fadeIn = Mathf.Clamp01(scrollPosition / fadeDistance);
            float fadeOut = Mathf.Clamp01((effectiveLoopDistance - scrollPosition) / fadeDistance);
            creditsGroup.alpha = Mathf.Min(fadeIn, fadeOut);
        }
    }

    private void AnimateBackground()
    {
        for (int i = 0; i < shapeOrigins.Length; i++)
        {
            RectTransform shape = backgroundShapes[i];
            if (shape == null)
                continue;

            float phase = Time.unscaledTime * backgroundSpeed + i * 1.73f;
            shape.anchoredPosition = shapeOrigins[i] + new Vector2(
                Mathf.Sin(phase) * backgroundAmplitude,
                Mathf.Cos(phase * .83f) * backgroundAmplitude);
            float pulse = 1f + Mathf.Sin(phase * .7f) * .035f;
            shape.localScale = Vector3.one * pulse;
        }
    }

    public void ReturnToTester()
    {
        SceneManager.LoadScene("DualSenseTester");
    }

    public void OpenGitHub()
    {
        Application.OpenURL("https://github.com/jpparein/DualSenseLab");
    }
}
