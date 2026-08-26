using System;
using System.Linq;
using System.Threading;
using HidSharp;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.DualShock;
using UnityEngine.UI;

public sealed class DualSenseBatteryController : MonoBehaviour
{
    public static Vector3 GyroscopeRaw => new Vector3(gyroX, gyroY, gyroZ);
    public static Vector3 AccelerometerRaw => new Vector3(accelX, accelY, accelZ);
    public static bool MotionAvailable => motionAvailable;
    public static bool TouchActive => touchActive;
    public static bool TouchAvailable => touchAvailable;
    public static Vector2 TouchPositionNormalized => new Vector2(
        Mathf.Clamp01(touchX / 1919f),
        Mathf.Clamp01(touchY / 1079f));
    private static volatile int gyroX, gyroY, gyroZ, accelX, accelY, accelZ;
    private static volatile bool motionAvailable;
    private static volatile int touchX, touchY;
    private static volatile bool touchActive, touchAvailable;
    [SerializeField] private Image batteryFill;
    [SerializeField] private Text percentageText;
    [SerializeField] private Text statusText;
    [SerializeField] private Text connectionText;
    [SerializeField] private Color normalColor = Color.cyan;
    [SerializeField] private Color lowColor = new Color(1f, .25f, .2f, 1f);
    private Thread readerThread;
    private volatile bool stopRequested, reportReceived;
    private volatile int pendingLevel = -1, pendingState, pendingConnection;
    private string readerError;
    private float nextReaderRetryTime;

    private void OnEnable()
    {
        InputSystem.onDeviceChange += OnDeviceChange;
        ShowUnknown("Recherche de la batterie…");
        StartReader();
    }

    private void Update()
    {
        if (reportReceived)
        {
            reportReceived = false;
            float level = Mathf.Clamp01(pendingLevel / 100f);
            ShowBattery(level, pendingState == 2 ? "Chargée" : pendingState == 1 ? "En charge" : "Sur batterie", pendingConnection == 2 ? "Bluetooth" : "USB");
        }
        else if (!string.IsNullOrEmpty(readerError)) { ShowUnknown(readerError); readerError = null; }

        bool gamepadConnected = DualSenseDetector.Manette != null && DualSenseDetector.Manette.added;
        bool readerStopped = readerThread == null || !readerThread.IsAlive;
        if (readerStopped && Time.unscaledTime >= nextReaderRetryTime)
        {
            StartReader();
        }
        else if (!gamepadConnected) ShowUnknown("Manette déconnectée");
    }

    private void OnDeviceChange(InputDevice device, InputDeviceChange change)
    {
        if (device is not DualSenseGamepadHID) return;

        if (change == InputDeviceChange.Added || change == InputDeviceChange.Reconnected ||
            change == InputDeviceChange.Enabled || change == InputDeviceChange.ConfigurationChanged)
        {
            nextReaderRetryTime = 0f;
        }
        else if (change == InputDeviceChange.Disconnected || change == InputDeviceChange.Removed)
        {
            ShowUnknown("Manette déconnectée");
        }
    }

    private void StartReader()
    {
        StopReader();
        readerError = null;
        reportReceived = false;
        nextReaderRetryTime = Time.unscaledTime + 1.25f;
        gyroX = gyroY = gyroZ = 0;
        accelX = accelY = accelZ = 0;
        motionAvailable = false;
        touchX = touchY = 0;
        touchActive = touchAvailable = false;
        stopRequested = false;
        readerThread = new Thread(ReadHidReports) { IsBackground = true, Name = "DualSense Battery Reader" };
        readerThread.Start();
    }

    private void ReadHidReports()
    {
        while (!stopRequested)
        {
            try
            {
                HidDevice device = DeviceList.Local.GetHidDevices(0x054C, 0x0CE6)
                    .OrderByDescending(d => d.GetMaxInputReportLength())
                    .FirstOrDefault(d => d.GetMaxInputReportLength() >= 64);
                if (device == null)
                {
                    Thread.Sleep(250);
                    continue;
                }

                if (!device.TryOpen(out HidStream stream))
                {
                    readerError = "Accès HID refusé par Windows";
                    Thread.Sleep(500);
                    continue;
                }

                using (stream)
                {
                    stream.ReadTimeout = 500;
                    byte[] report = new byte[device.GetMaxInputReportLength()];
                    int consecutiveTimeouts = 0;
                    while (!stopRequested && consecutiveTimeouts < 4)
                    {
                        try
                        {
                            ParseReport(report, stream.Read(report, 0, report.Length));
                            consecutiveTimeouts = 0;
                        }
                        catch (TimeoutException)
                        {
                            consecutiveTimeouts++;
                        }
                    }
                }
            }
            catch (Exception e)
            {
                if (!stopRequested) readerError = "Lecture impossible : " + e.Message;
                Thread.Sleep(350);
            }
        }
    }

    private void ParseReport(byte[] report, int length)
    {
        int offset, motionOffset, connection;
        if (length > 55 && report[0] == 0x31) { offset = 54; motionOffset = 17; connection = 2; }
        else if (length > 54 && report[0] == 0x01) { offset = 53; motionOffset = 16; connection = 1; }
        else return;
        gyroX = ReadInt16(report, motionOffset); gyroY = ReadInt16(report, motionOffset + 2); gyroZ = ReadInt16(report, motionOffset + 4);
        accelX = ReadInt16(report, motionOffset + 6); accelY = ReadInt16(report, motionOffset + 8); accelZ = ReadInt16(report, motionOffset + 10);
        motionAvailable = true;
        ParseTouch(report, length, motionOffset + 17);
        byte battery0 = report[offset], battery1 = report[offset + 1];
        int level = Mathf.Clamp(Mathf.RoundToInt((battery0 & 0x0F) * 100f / 8f), 0, 100);
        pendingLevel = level;
        pendingState = ((battery0 & 0x20) != 0 || level >= 100) ? 2 : (battery1 & 0x08) != 0 ? 1 : 0;
        pendingConnection = connection; reportReceived = true;
    }

    private static short ReadInt16(byte[] report, int offset) => (short)(report[offset] | report[offset + 1] << 8);

    private static void ParseTouch(byte[] report, int length, int firstTouchOffset)
    {
        if (firstTouchOffset + 7 >= length) return;

        touchAvailable = true;
        int secondTouchOffset = firstTouchOffset + 4;
        bool firstActive = (report[firstTouchOffset] & 0x80) == 0;
        bool secondActive = (report[secondTouchOffset] & 0x80) == 0;
        int touchOffset = firstActive ? firstTouchOffset : secondActive ? secondTouchOffset : -1;
        touchActive = touchOffset >= 0;
        if (!touchActive) return;

        touchX = report[touchOffset + 1] | (report[touchOffset + 2] & 0x0F) << 8;
        touchY = (report[touchOffset + 2] >> 4) | report[touchOffset + 3] << 4;
    }

    private void ShowBattery(float level, string status, string connection)
    {
        if (batteryFill != null) { batteryFill.rectTransform.localScale = new Vector3(level, 1f, 1f); batteryFill.color = level <= .2f ? lowColor : normalColor; }
        if (percentageText != null) percentageText.text = Mathf.RoundToInt(level * 100f) + " %";
        if (statusText != null) statusText.text = status;
        if (connectionText != null) connectionText.text = connection;
    }

    private void ShowUnknown(string message)
    {
        if (batteryFill != null) batteryFill.rectTransform.localScale = new Vector3(0f, 1f, 1f);
        if (percentageText != null) percentageText.text = "-- %";
        if (statusText != null) statusText.text = message;
        if (connectionText != null) connectionText.text = "USB / Bluetooth";
    }

    private void StopReader()
    {
        stopRequested = true;
        if (readerThread != null && readerThread.IsAlive) readerThread.Join(1200);
        readerThread = null;
        motionAvailable = false;
        touchActive = touchAvailable = false;
    }
    private void OnDisable()
    {
        InputSystem.onDeviceChange -= OnDeviceChange;
        StopReader();
    }
    private void OnDestroy() => StopReader();
}
