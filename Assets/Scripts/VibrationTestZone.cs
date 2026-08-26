using UnityEngine;
using UnityEngine.InputSystem;

public sealed class VibrationTestZone : MonoBehaviour
{
    [SerializeField, Range(0f, 1f)] private float moteurGrave = 1f;
    [SerializeField, Range(0f, 1f)] private float moteurAigu = 1f;
    [SerializeField] private bool joueurDetecte;
    [SerializeField] private bool manetteDetectee;
    [SerializeField] private bool vibrationActive;

    private CharacterController joueurDansLaZone;
    private Gamepad manetteEnVibration;

    public bool JoueurDetecte => joueurDetecte;

    private void OnTriggerEnter(Collider other)
    {
        Activate(other);
    }

    private void OnTriggerStay(Collider other)
    {
        Activate(other);
    }

    private void OnTriggerExit(Collider other)
    {
        CharacterController joueur = other.GetComponentInParent<CharacterController>();
        if (joueur == null || joueur != joueurDansLaZone)
            return;

        StopVibration();
        joueurDansLaZone = null;
        joueurDetecte = false;
    }

    private void OnDisable()
    {
        StopVibration();
        joueurDansLaZone = null;
        joueurDetecte = false;
    }

    private void Activate(Collider other)
    {
        CharacterController joueur = other.GetComponentInParent<CharacterController>();
        if (joueur == null)
            return;

        joueurDansLaZone = joueur;
        joueurDetecte = true;

        if (vibrationActive && manetteEnVibration != null && manetteEnVibration.added)
            return;

        Gamepad gamepad = Gamepad.current;
        if (gamepad == null || !gamepad.added)
        {
            foreach (Gamepad pad in Gamepad.all)
            {
                if (!pad.added)
                    continue;

                gamepad = pad;
                break;
            }
        }

        manetteDetectee = gamepad != null && gamepad.added;
        if (!manetteDetectee)
            return;

        manetteEnVibration = gamepad;
        manetteEnVibration.SetMotorSpeeds(moteurGrave, moteurAigu);
        vibrationActive = true;
    }

    private void StopVibration()
    {
        if (manetteEnVibration != null)
            manetteEnVibration.ResetHaptics();

        manetteEnVibration = null;
        manetteDetectee = false;
        vibrationActive = false;
    }
}
