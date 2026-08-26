using System;
using UnityEngine;
using UnityEngine.UI;

public sealed class DualSenseAudioTestController : MonoBehaviour
{
    [SerializeField] private Button speakerButton;
    [SerializeField] private Button microphoneButton;
    [SerializeField] private Button stopButton;
    [SerializeField] private Image microphoneLevel;
    [SerializeField] private Text statusText;
    [SerializeField] private Text microphoneValueText;

    private AudioSource audioSource;
    private AudioClip speakerClip;
    private AudioClip microphoneClip;
    private string microphoneDevice;
    private readonly float[] microphoneSamples = new float[256];

    private void Awake()
    {
        audioSource = gameObject.GetComponent<AudioSource>();
        if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.loop = false;
        audioSource.mute = false;
        audioSource.volume = 1f;
        audioSource.spatialBlend = 0f;
        audioSource.bypassEffects = true;
        audioSource.bypassListenerEffects = true;
        audioSource.bypassReverbZones = true;
        BuildSpeakerClip();
        if (speakerButton != null) speakerButton.onClick.AddListener(TestSpeaker);
        if (microphoneButton != null) microphoneButton.onClick.AddListener(StartMicrophoneTest);
        if (stopButton != null) stopButton.onClick.AddListener(StopAllTests);
        SetMicrophoneLevel(0f);
    }

    private void Update()
    {
        if (microphoneClip == null || string.IsNullOrEmpty(microphoneDevice)) return;
        int position = Microphone.GetPosition(microphoneDevice);
        if (position <= 0) return;
        int start = position - microphoneSamples.Length;
        if (start < 0) start += microphoneClip.samples;
        microphoneClip.GetData(microphoneSamples, start);
        float sum = 0f;
        for (int i = 0; i < microphoneSamples.Length; i++) sum += microphoneSamples[i] * microphoneSamples[i];
        float level = Mathf.Clamp01(Mathf.Sqrt(sum / microphoneSamples.Length) * 8f);
        SetMicrophoneLevel(level);
    }

    private void TestSpeaker()
    {
        if (audioSource == null) return;
        AudioListener.pause = false;
        AudioListener.volume = 1f;
        if (speakerClip == null) BuildSpeakerClip();
        audioSource.enabled = true;
        audioSource.mute = false;
        audioSource.volume = 1f;
        audioSource.Stop();
        audioSource.clip = speakerClip;
        audioSource.Play();
        SetStatus(audioSource.isPlaying
            ? "Signal joué sur la sortie Windows active"
            : "Échec de lecture audio");
    }

    private void BuildSpeakerClip()
    {
        const int sampleRate = 48000;
        const float duration = 1.2f;
        int sampleCount = Mathf.RoundToInt(sampleRate * duration);
        speakerClip = AudioClip.Create("DualSense Speaker Test", sampleCount, 1, sampleRate, false);
        float[] samples = new float[sampleCount];
        for (int i = 0; i < sampleCount; i++)
        {
            float time = i / (float)sampleRate;
            float envelope = Mathf.Sin(Mathf.PI * i / (sampleCount - 1));
            float tone = Mathf.Sin(2f * Mathf.PI * 700f * time) * .65f;
            tone += Mathf.Sin(2f * Mathf.PI * 1050f * time) * .25f;
            samples[i] = tone * envelope;
        }
        speakerClip.SetData(samples, 0);
    }

    private void StartMicrophoneTest()
    {
        StopMicrophone();
        string[] devices = Microphone.devices;
        if (devices == null || devices.Length == 0)
        {
            SetStatus("Aucun microphone détecté");
            return;
        }

        microphoneDevice = Array.Find(devices, IsControllerMicrophone) ?? devices[0];
        microphoneClip = Microphone.Start(microphoneDevice, true, 1, 44100);
        if (microphoneClip == null)
        {
            microphoneDevice = null;
            SetStatus("Impossible de démarrer le microphone");
            return;
        }
        SetStatus("Micro : " + microphoneDevice);
    }

    private static bool IsControllerMicrophone(string device)
    {
        string value = device.ToLowerInvariant();
        return value.Contains("dualsense") || value.Contains("wireless controller") ||
               value.Contains("controller") || value.Contains("manette");
    }

    private void StopAllTests()
    {
        if (audioSource != null) audioSource.Stop();
        StopMicrophone();
        SetStatus("Tests audio arrêtés");
    }

    private void StopMicrophone()
    {
        if (!string.IsNullOrEmpty(microphoneDevice) && Microphone.IsRecording(microphoneDevice))
            Microphone.End(microphoneDevice);
        microphoneClip = null;
        microphoneDevice = null;
        SetMicrophoneLevel(0f);
    }

    private void SetMicrophoneLevel(float level)
    {
        if (microphoneLevel != null) microphoneLevel.rectTransform.localScale = new Vector3(level, 1f, 1f);
        if (microphoneValueText != null) microphoneValueText.text = Mathf.RoundToInt(level * 100f) + " %";
    }

    private void SetStatus(string value)
    {
        if (statusText != null) statusText.text = value;
    }

    private void OnDisable() => StopAllTests();
    private void OnDestroy() => StopAllTests();
}
