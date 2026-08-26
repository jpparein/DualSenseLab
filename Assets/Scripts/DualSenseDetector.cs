using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.DualShock;
using UnityEngine.SceneManagement;

public class DualSenseDetector : MonoBehaviour
{
    [Header("Interface")]
    [SerializeField] private TMP_Text texteStatus;
    [SerializeField, Min(0.5f)] private float vitesseClignotement = 2.5f;

    private bool clignoter;

    public static DualSenseGamepadHID Manette { get; private set; }

    private void OnEnable()
    {
        InputSystem.onDeviceChange += OnDeviceChange;
        RechercherDualSense();
    }

    private void OnDisable()
    {
        InputSystem.onDeviceChange -= OnDeviceChange;
        if (texteStatus != null) texteStatus.alpha = 1f;
    }

    private void Update()
    {
        if (texteStatus == null || !clignoter) return;
        float pulsation = (Mathf.Sin(Time.unscaledTime * vitesseClignotement * Mathf.PI * 2f) + 1f) * 0.5f;
        texteStatus.alpha = Mathf.Lerp(0.18f, 1f, pulsation);
    }

    private void RechercherDualSense()
    {
        Manette = null;

        foreach (InputDevice device in InputSystem.devices)
        {
            if (device is DualSenseGamepadHID dualSense)
            {
                Manette = dualSense;
                AfficherConnectee();
                return;
            }
        }

        AfficherDeconnectee();
    }

    private void OnDeviceChange(
        InputDevice device,
        InputDeviceChange changement)
    {
        if (device is not DualSenseGamepadHID dualSense)
            return;

        switch (changement)
        {
            case InputDeviceChange.Added:
            case InputDeviceChange.Reconnected:
                Manette = dualSense;
                AfficherConnectee();
                break;

            case InputDeviceChange.Disconnected:
            case InputDeviceChange.Removed:
                if (Manette == dualSense)
                    Manette = null;

                AfficherDeconnectee();
                break;
        }
    }

    private void AfficherConnectee()
    {
        if (texteStatus == null)
            return;

        clignoter = false;
        texteStatus.alpha = 1f;
        texteStatus.text =
            "<color=#55FF55><b>DUALSENSE CONNECTÉE</b></color>\n" +
            "Manette prête pour les tests";
    }

    private void AfficherDeconnectee()
    {
        if (texteStatus == null)
            return;

        clignoter = true;
        texteStatus.alpha = 1f;
        texteStatus.text =
            "<color=#FF5555><b>AUCUNE DUALSENSE</b></color>\n" +
            "Branche la manette en USB ou en Bluetooth";
    }

    public void LoadGame()
    {
        SceneManager.LoadScene("SCENE DE JEU");
    }
}
