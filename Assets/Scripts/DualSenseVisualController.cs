using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UI;

public sealed class DualSenseVisualController : MonoBehaviour
{
    [Header("Couleurs")]
    [SerializeField] private Color activeColor = Color.cyan;
    [SerializeField, Min(1f)] private float colorTransitionSpeed = 18f;

    [Header("Mouvement")]
    [SerializeField, Min(0f)] private float stickMaxDistance = 18f;
    [SerializeField, Min(0f)] private float triggerMaxVerticalDistance = 22f;
    [SerializeField, Min(0f)] private float diagnosticStickMaxDistance = 82f;

    [Header("Test vibrations")]
    [SerializeField, Range(0f, 1f)] private float vibrationTestIntensity = 0.75f;
    [SerializeField, Min(0.1f)] private float vibrationTestDuration = 1f;

    [Header("Images")]
    [SerializeField] private Image cross;
    [SerializeField] private Image circle;
    [SerializeField] private Image square;
    [SerializeField] private Image triangle;
    [SerializeField] private Image dpadUp;
    [SerializeField] private Image dpadDown;
    [SerializeField] private Image dpadLeft;
    [SerializeField] private Image dpadRight;
    [SerializeField] private Image l1;
    [SerializeField] private Image r1;
    [SerializeField] private Image l2;
    [SerializeField] private Image r2;
    [SerializeField] private Image l3;
    [SerializeField] private Image r3;
    [SerializeField] private Image create;
    [SerializeField] private Image options;
    [SerializeField] private Image ps;
    [SerializeField] private Image micro;
    [SerializeField] private Image touchpad;
    [SerializeField] private Image leftStick;
    [SerializeField] private Image rightStick;
    [SerializeField] private Image leftStickDiagnosticDot;
    [SerializeField] private Image rightStickDiagnosticDot;
    [SerializeField] private Text leftStickDiagnosticText;
    [SerializeField] private Text rightStickDiagnosticText;
    [SerializeField] private Text l2ValueText;
    [SerializeField] private Text r2ValueText;
    [SerializeField] private Image touchpadPoint;

    private readonly Dictionary<Image, float> targets = new Dictionary<Image, float>();
    private Vector2 leftStickOrigin;
    private Vector2 rightStickOrigin;
    private Vector2 l2Origin;
    private Vector2 r2Origin;
    private Vector2 leftDiagnosticOrigin;
    private Vector2 rightDiagnosticOrigin;
    private Gamepad vibratingGamepad;
    private float vibrationTimeRemaining;
    private float lowMotorSpeed;
    private float highMotorSpeed;
    [SerializeField] private Text vibrationIntensityText;
    [SerializeField] private Button lowMotorButton;
    [SerializeField] private Button highMotorButton;
    [SerializeField] private Button bothMotorsButton;
    [SerializeField] private Button stopMotorsButton;
    [SerializeField] private Button decreaseVibrationButton;
    [SerializeField] private Button increaseVibrationButton;
    [SerializeField] private Image lowMotorButtonImage;
    [SerializeField] private Image highMotorButtonImage;
    [SerializeField] private Image bothMotorsButtonImage;

    private void Awake()
    {
        leftStickOrigin = PositionOf(leftStick);
        rightStickOrigin = PositionOf(rightStick);
        l2Origin = PositionOf(l2);
        r2Origin = PositionOf(r2);
        leftDiagnosticOrigin = PositionOf(leftStickDiagnosticDot);
        rightDiagnosticOrigin = PositionOf(rightStickDiagnosticDot);
        Register(cross, circle, square, triangle, dpadUp, dpadDown, dpadLeft, dpadRight,
            l1, r1, l2, r2, l3, r3, create, options, ps, micro, touchpad, leftStick, rightStick);
        BindVibrationTestControls();
    }

    private void OnEnable()
    {
        ResetVisuals(true);
    }

    private void Update()
    {
        UpdateVibrationTest();
        Gamepad gamepad = Gamepad.current;
        if (gamepad == null)
        {
            ResetVisuals(false);
            AnimateColors();
            return;
        }

        Set(cross, gamepad.buttonSouth.isPressed);
        Set(circle, gamepad.buttonEast.isPressed);
        Set(square, gamepad.buttonWest.isPressed);
        Set(triangle, gamepad.buttonNorth.isPressed);
        Set(dpadUp, gamepad.dpad.up.isPressed);
        Set(dpadDown, gamepad.dpad.down.isPressed);
        Set(dpadLeft, gamepad.dpad.left.isPressed);
        Set(dpadRight, gamepad.dpad.right.isPressed);
        Set(l1, gamepad.leftShoulder.isPressed);
        Set(r1, gamepad.rightShoulder.isPressed);
        Set(l3, gamepad.leftStickButton.isPressed);
        Set(r3, gamepad.rightStickButton.isPressed);
        Set(create, gamepad.selectButton.isPressed);
        Set(options, gamepad.startButton.isPressed);
        Set(ps, Pressed(gamepad, "systemButton", "psButton"));
        Set(micro, Pressed(gamepad, "micButton", "microphoneButton"));
        Set(touchpad, Pressed(gamepad, "touchpadButton", "touchpadPress"));
        UpdateTouchpadPoint();

        float leftTrigger = Mathf.Clamp01(gamepad.leftTrigger.ReadValue());
        float rightTrigger = Mathf.Clamp01(gamepad.rightTrigger.ReadValue());
        Set(l2, leftTrigger);
        Set(r2, rightTrigger);
        SetTriggerValueText(l2ValueText, leftTrigger);
        SetTriggerValueText(r2ValueText, rightTrigger);

        Vector2 leftValue = gamepad.leftStick.ReadValue();
        Vector2 rightValue = gamepad.rightStick.ReadValue();
        Vector2 leftRawValue = gamepad.leftStick.ReadUnprocessedValue();
        Vector2 rightRawValue = gamepad.rightStick.ReadUnprocessedValue();
        Move(leftStick, leftStickOrigin + leftValue * stickMaxDistance);
        Move(l3, leftStickOrigin + leftValue * stickMaxDistance);
        Move(rightStick, rightStickOrigin + rightValue * stickMaxDistance);
        Move(r3, rightStickOrigin + rightValue * stickMaxDistance);
        Move(l2, l2Origin + Vector2.up * (leftTrigger * triggerMaxVerticalDistance));
        Move(r2, r2Origin + Vector2.up * (rightTrigger * triggerMaxVerticalDistance));
        leftRawValue = Vector2.ClampMagnitude(leftRawValue, 1f);
        rightRawValue = Vector2.ClampMagnitude(rightRawValue, 1f);
        Move(leftStickDiagnosticDot, leftDiagnosticOrigin + leftRawValue * diagnosticStickMaxDistance);
        Move(rightStickDiagnosticDot, rightDiagnosticOrigin + rightRawValue * diagnosticStickMaxDistance);
        SetDiagnosticText(leftStickDiagnosticText, "STICK GAUCHE", leftRawValue);
        SetDiagnosticText(rightStickDiagnosticText, "STICK DROIT", rightRawValue);

        AnimateColors();
    }

    private void OnDisable() => StopVibrationTest();
    private void OnDestroy() => StopVibrationTest();

    private void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus) StopVibrationTest();
    }

    private void StartVibrationTest(float low, float high)
    {
        StopVibrationTest();
        Gamepad gamepad = Gamepad.current;
        if (gamepad == null) return;

        vibratingGamepad = gamepad;
        lowMotorSpeed = Mathf.Clamp01(low) * vibrationTestIntensity;
        highMotorSpeed = Mathf.Clamp01(high) * vibrationTestIntensity;
        vibrationTimeRemaining = vibrationTestDuration;
        vibratingGamepad.SetMotorSpeeds(lowMotorSpeed, highMotorSpeed);
        RefreshVibrationButtons();
    }

    private void UpdateVibrationTest()
    {
        if (vibratingGamepad == null) return;
        if (Gamepad.current != vibratingGamepad || !vibratingGamepad.added)
        {
            StopVibrationTest();
            return;
        }

        vibrationTimeRemaining -= Time.unscaledDeltaTime;
        if (vibrationTimeRemaining <= 0f) StopVibrationTest();
    }

    private void StopVibrationTest()
    {
        if (vibratingGamepad != null)
        {
            vibratingGamepad.ResetHaptics();
            vibratingGamepad = null;
        }
        vibrationTimeRemaining = 0f;
        lowMotorSpeed = 0f;
        highMotorSpeed = 0f;
        RefreshVibrationButtons();
    }

    private void ChangeVibrationIntensity(float delta)
    {
        vibrationTestIntensity = Mathf.Clamp01(vibrationTestIntensity + delta);
        if (vibratingGamepad != null)
            vibratingGamepad.SetMotorSpeeds(
                lowMotorSpeed > 0f ? vibrationTestIntensity : 0f,
                highMotorSpeed > 0f ? vibrationTestIntensity : 0f);
        RefreshVibrationButtons();
    }

    private void BindVibrationTestControls()
    {
        if (lowMotorButton != null) lowMotorButton.onClick.AddListener(() => StartVibrationTest(1f, 0f));
        if (highMotorButton != null) highMotorButton.onClick.AddListener(() => StartVibrationTest(0f, 1f));
        if (bothMotorsButton != null) bothMotorsButton.onClick.AddListener(() => StartVibrationTest(1f, 1f));
        if (stopMotorsButton != null) stopMotorsButton.onClick.AddListener(StopVibrationTest);
        if (decreaseVibrationButton != null) decreaseVibrationButton.onClick.AddListener(() => ChangeVibrationIntensity(-0.1f));
        if (increaseVibrationButton != null) increaseVibrationButton.onClick.AddListener(() => ChangeVibrationIntensity(0.1f));
        RefreshVibrationButtons();
    }

    private void RefreshVibrationButtons()
    {
        Color idle = new Color(0.12f, 0.14f, 0.19f, 1f);
        if (lowMotorButtonImage != null) lowMotorButtonImage.color = lowMotorSpeed > 0f ? activeColor : idle;
        if (highMotorButtonImage != null) highMotorButtonImage.color = highMotorSpeed > 0f ? activeColor : idle;
        if (bothMotorsButtonImage != null) bothMotorsButtonImage.color = lowMotorSpeed > 0f && highMotorSpeed > 0f ? activeColor : idle;
        if (vibrationIntensityText != null) vibrationIntensityText.text = $"{Mathf.RoundToInt(vibrationTestIntensity * 100f)} %";
    }

    private void ResetVisuals(bool immediate)
    {
        foreach (Image image in new List<Image>(targets.Keys))
        {
            targets[image] = 0f;
            if (immediate && image != null) image.color = Color.white;
        }
        Move(leftStick, leftStickOrigin);
        Move(l3, leftStickOrigin);
        Move(rightStick, rightStickOrigin);
        Move(r3, rightStickOrigin);
        Move(l2, l2Origin);
        Move(r2, r2Origin);
        Move(leftStickDiagnosticDot, leftDiagnosticOrigin);
        Move(rightStickDiagnosticDot, rightDiagnosticOrigin);
        SetDiagnosticText(leftStickDiagnosticText, "STICK GAUCHE", Vector2.zero);
        SetDiagnosticText(rightStickDiagnosticText, "STICK DROIT", Vector2.zero);
        SetTriggerValueText(l2ValueText, 0f);
        SetTriggerValueText(r2ValueText, 0f);
        if (touchpadPoint != null) touchpadPoint.gameObject.SetActive(false);
    }

    private void AnimateColors()
    {
        float amount = 1f - Mathf.Exp(-colorTransitionSpeed * Time.unscaledDeltaTime);
        foreach (KeyValuePair<Image, float> item in targets)
        {
            if (item.Key == null) continue;
            Color wanted = Color.Lerp(Color.white, activeColor, item.Value);
            item.Key.color = Color.Lerp(item.Key.color, wanted, amount);
        }
    }

    private void Register(params Image[] images)
    {
        foreach (Image image in images)
            if (image != null && !targets.ContainsKey(image)) targets.Add(image, 0f);
    }

    private void Set(Image image, bool pressed) => Set(image, pressed ? 1f : 0f);

    private void Set(Image image, float value)
    {
        if (image != null) targets[image] = Mathf.Clamp01(value);
    }

    private static bool Pressed(Gamepad gamepad, params string[] controlNames)
    {
        foreach (string controlName in controlNames)
        {
            ButtonControl button = gamepad.TryGetChildControl<ButtonControl>(controlName);
            if (button != null && button.isPressed) return true;
        }
        return false;
    }

    private static Vector2 PositionOf(Image image) => image == null ? Vector2.zero : image.rectTransform.anchoredPosition;
    private static void Move(Image image, Vector2 position)
    {
        if (image != null) image.rectTransform.anchoredPosition = position;
    }

    private static void SetDiagnosticText(Text label, string title, Vector2 value)
    {
        if (label != null) label.text = $"{title}\nX {value.x:+0.000;-0.000;+0.000}   Y {value.y:+0.000;-0.000;+0.000}";
    }

    private static void SetTriggerValueText(Text label, float value)
    {
        if (label != null) label.text = Mathf.Clamp01(value).ToString("0.00");
    }

    private void UpdateTouchpadPoint()
    {
        if (touchpadPoint == null || touchpad == null) return;

        bool visible = DualSenseBatteryController.TouchAvailable && DualSenseBatteryController.TouchActive;
        touchpadPoint.gameObject.SetActive(visible);
        if (!visible) return;

        Vector2 value = DualSenseBatteryController.TouchPositionNormalized;
        Rect rect = touchpad.rectTransform.rect;
        float halfHeight = Mathf.Max(0f, (rect.height - touchpadPoint.rectTransform.rect.height) * .5f - 10f);
        float vertical = Mathf.Lerp(-halfHeight, halfHeight, 1f - value.y);
        float heightRatio = halfHeight <= 0f ? .5f : Mathf.InverseLerp(-halfHeight, halfHeight, vertical);
        float halfWidth = Mathf.Lerp(rect.width * .37f, rect.width * .44f, heightRatio);
        halfWidth = Mathf.Max(0f, halfWidth - touchpadPoint.rectTransform.rect.width * .5f);
        touchpadPoint.rectTransform.anchoredPosition = new Vector2(Mathf.Lerp(-halfWidth, halfWidth, value.x), vertical);
    }
}
