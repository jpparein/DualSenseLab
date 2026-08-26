using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.DualShock;
using UnityEngine.InputSystem.Haptics;

public class Zone : MonoBehaviour
{
    [SerializeField, Range(0f, 1f)] private float vibrationIntensity = 1f;
    [SerializeField] private bool vibrationActive;
    [SerializeField] private bool dualSenseDetected;

    private IDualMotorRumble activeRumble;

    public bool VibrationActive => vibrationActive;
    public bool DualSenseDetected => dualSenseDetected;

    public void EnterVibrationZone(float lowMotor, float highMotor)
    {
        Gamepad gamepad = DualSenseDetector.Manette;
        if (gamepad == null || !gamepad.added)
            gamepad = Gamepad.all.OfType<DualSenseGamepadHID>().FirstOrDefault(pad => pad.added);
        if (gamepad == null || !gamepad.added)
            gamepad = Gamepad.current;

        dualSenseDetected = gamepad is IDualMotorRumble;
        if (gamepad is not IDualMotorRumble rumble)
            return;

        activeRumble = rumble;
        activeRumble.SetMotorSpeeds(
            Mathf.Clamp01(lowMotor * vibrationIntensity),
            Mathf.Clamp01(highMotor * vibrationIntensity));
        vibrationActive = true;
    }

    public void ExitVibrationZone()
    {
        StopVibration();
    }

    private void OnDisable()
    {
        StopVibration();
    }

    private void OnDestroy()
    {
        StopVibration();
    }

    private void StopVibration()
    {
        activeRumble?.ResetHaptics();
        activeRumble = null;
        vibrationActive = false;
    }
}
