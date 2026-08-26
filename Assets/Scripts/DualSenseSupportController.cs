using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public sealed class DualSenseSupportController : MonoBehaviour
{
    [Header("Lien configurable")]
    [SerializeField, Tooltip("Adresse HTTPS ouverte par le bouton FAIRE UN DON.")]
    private string donationUrl = "";

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame ||
            Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame)
            ReturnToTester();
    }

    public void OpenDonationPage()
    {
        string address = donationUrl != null ? donationUrl.Trim() : string.Empty;
        if (!Uri.TryCreate(address, UriKind.Absolute, out Uri uri) ||
            uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp)
        {
            Debug.LogWarning("Renseigne une URL HTTP ou HTTPS valide dans Donation Url.", this);
            return;
        }

        Application.OpenURL(uri.AbsoluteUri);
    }

    public void ReturnToTester()
    {
        SceneManager.LoadScene("DualSenseTester");
    }
}
