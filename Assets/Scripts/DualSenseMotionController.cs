using UnityEngine;
using UnityEngine.UI;

public sealed class DualSenseMotionController : MonoBehaviour
{
    [SerializeField] private Text gyroscopeText;
    [SerializeField] private Text accelerometerText;
    [SerializeField] private RectTransform gyroscopeDot;
    [SerializeField] private RectTransform accelerometerDot;
    [SerializeField] private RectTransform gyroscopeSide;
    [SerializeField] private Transform gyroscopeModel3D;
    [SerializeField] private RectTransform accelerometerPulse;
    [SerializeField] private Image accelerometerGFill;
    [SerializeField, Min(1f)] private float dotDistance = 34f;
    [SerializeField, Min(1f)] private float accelerometerRange = 8192f;
    [SerializeField, Min(0.1f)] private float gyroUnitsPerDegree = 16.4f;
    [SerializeField, Min(0f)] private float gyroDeadZone = 8f;
    [SerializeField, Min(0.1f)] private float gyroBiasCalibrationDuration = 0.6f;
    [SerializeField, Min(0f)] private float accelerometerCorrectionSpeed = 4f;
    [SerializeField, Range(0.05f, 0.5f)] private float accelerometerTrustRange = 0.25f;
    private Vector2 accelOrigin, gyroFaceOrigin, gyroSideOrigin;
    private Vector3 gyroFaceScale;
    private Quaternion gyroFaceRotation;
    private Quaternion gyroModelOrigin;
    private Vector3 gyroModelOriginPosition;
    private Quaternion sensorOrientation = Quaternion.identity;
    private Vector3 relativeAngles;
    private Vector3 gyroBias;
    private Vector3 gyroBiasAccumulator;
    private int gyroBiasSampleCount;
    private float gyroBiasCalibrationTime;
    private bool gyroBiasCalibrated;
    private bool orientationInitialized;

    private void Awake()
    {
        if (gyroscopeDot != null)
        {
            gyroFaceOrigin = gyroscopeDot.anchoredPosition;
            gyroFaceScale = gyroscopeDot.localScale;
            gyroFaceRotation = gyroscopeDot.localRotation;
        }
        if (gyroscopeSide != null) gyroSideOrigin = gyroscopeSide.anchoredPosition;
        if (gyroscopeModel3D != null)
        {
            gyroModelOrigin = Quaternion.identity;
            gyroModelOriginPosition = gyroscopeModel3D.localPosition;
        }
        if (accelerometerDot != null) accelOrigin = accelerometerDot.anchoredPosition;
    }

    private void OnEnable()
    {
        relativeAngles = Vector3.zero;
        sensorOrientation = Quaternion.identity;
        gyroBias = Vector3.zero;
        gyroBiasAccumulator = Vector3.zero;
        gyroBiasSampleCount = 0;
        gyroBiasCalibrationTime = 0f;
        gyroBiasCalibrated = false;
        orientationInitialized = false;
        if (gyroscopeModel3D != null)
        {
            gyroscopeModel3D.localPosition = gyroModelOriginPosition;
            gyroscopeModel3D.localRotation = gyroModelOrigin;
        }
    }

    private void Update()
    {
        if (!DualSenseBatteryController.MotionAvailable) return;
        Vector3 gyro = DualSenseBatteryController.GyroscopeRaw;
        Vector3 accel = DualSenseBatteryController.AccelerometerRaw;
        Vector3 displayGravity = new Vector3(accel.x, accel.y, -accel.z);
        float deltaTime = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        float gravityUnit = Mathf.Max(accelerometerRange, 1f);
        float gForce = accel.magnitude / gravityUnit;
        UpdateGyroscopeBias(gyro, gForce, deltaTime);
        if (!orientationInitialized && accel.sqrMagnitude > 1000000f)
        {
            // L'accéléromètre fournit immédiatement l'inclinaison réelle.
            // Le lacet ne peut pas être absolu sans magnétomètre : il démarre à zéro.
            sensorOrientation = Quaternion.FromToRotation(displayGravity.normalized, Vector3.up);
            relativeAngles = SignedEulerAngles(sensorOrientation);
            orientationInitialized = true;
            if (gyroscopeModel3D != null)
            {
                gyroscopeModel3D.localPosition = gyroModelOriginPosition;
                gyroscopeModel3D.localRotation = gyroModelOrigin * sensorOrientation;
            }
        }
        if (gyroscopeText != null) gyroscopeText.text = $"GYRO  X {gyro.x,6:0}  Y {gyro.y,6:0}  Z {gyro.z,6:0}";
        if (accelerometerText != null)
        {
            accelerometerText.text =
                $"X {accel.x / gravityUnit:+0.00;-0.00;0.00}  " +
                $"Y {accel.y / gravityUnit:+0.00;-0.00;0.00}  " +
                $"Z {accel.z / gravityUnit:+0.00;-0.00;0.00}   |   {gForce:0.00} G";
        }
        float smooth = 1f - Mathf.Exp(-18f * Time.unscaledDeltaTime);
        Vector3 correctedGyro = gyro - gyroBias;
        Vector3 angularVelocity = new Vector3(
            Mathf.Abs(correctedGyro.x) > gyroDeadZone ? correctedGyro.x / gyroUnitsPerDegree : 0f,
            Mathf.Abs(correctedGyro.y) > gyroDeadZone ? -correctedGyro.y / gyroUnitsPerDegree : 0f,
            Mathf.Abs(correctedGyro.z) > gyroDeadZone ? correctedGyro.z / gyroUnitsPerDegree : 0f);
        if (orientationInitialized)
        {
            Vector3 deltaAngles = angularVelocity * deltaTime;
            float deltaAngle = deltaAngles.magnitude;
            if (deltaAngle > 0.0001f)
                sensorOrientation = (sensorOrientation * Quaternion.AngleAxis(deltaAngle, deltaAngles / deltaAngle)).normalized;
        }
        if (orientationInitialized)
        {
            float accelerationError = Mathf.Abs(gForce - 1f);
            float accelerometerConfidence = 1f - Mathf.Clamp01(accelerationError / accelerometerTrustRange);
            if (displayGravity.sqrMagnitude > 0.0001f && accelerometerConfidence > 0f)
            {
                Vector3 measuredUpWorld = sensorOrientation * displayGravity.normalized;
                Quaternion gravityCorrection = Quaternion.FromToRotation(measuredUpWorld, Vector3.up);
                float correctionAmount = 1f - Mathf.Exp(-accelerometerCorrectionSpeed * accelerometerConfidence * deltaTime);
                sensorOrientation = Quaternion.Slerp(
                    sensorOrientation,
                    gravityCorrection * sensorOrientation,
                    correctionAmount).normalized;
            }
            relativeAngles = SignedEulerAngles(sensorOrientation);
        }
        if (gyroscopeModel3D != null)
        {
            Quaternion targetModelRotation = gyroModelOrigin * sensorOrientation;
            gyroscopeModel3D.localRotation = Quaternion.Slerp(
                gyroscopeModel3D.localRotation,
                targetModelRotation,
                smooth);
        }
        else if (gyroscopeDot != null)
        {
            Quaternion targetRotation = gyroFaceRotation * Quaternion.Euler(0f, 0f, relativeAngles.z);
            float gravityMagnitude = Mathf.Max(accel.magnitude, 1f);
            float lyingFlat = Mathf.Clamp01(Mathf.Abs(accel.y) / gravityMagnitude);
            float pitchScale = Mathf.Lerp(1f, .22f, lyingFlat);
            float yawScale = Mathf.Lerp(1f, .55f, Mathf.Abs(relativeAngles.y) / 90f);
            Vector3 targetScale = new Vector3(gyroFaceScale.x * yawScale, gyroFaceScale.y * pitchScale, gyroFaceScale.z);
            float verticalTilt = Mathf.Clamp(accel.z / gravityMagnitude, -1f, 1f);
            Vector2 targetPosition = gyroFaceOrigin + new Vector2(relativeAngles.y / 75f * 10f, verticalTilt * 8f);
            gyroscopeDot.localRotation = Quaternion.Slerp(gyroscopeDot.localRotation, targetRotation, smooth);
            gyroscopeDot.localScale = Vector3.Lerp(gyroscopeDot.localScale, targetScale, smooth);
            gyroscopeDot.anchoredPosition = Vector2.Lerp(gyroscopeDot.anchoredPosition, targetPosition, smooth);
        }
        if (gyroscopeSide != null)
        {
            Vector2 sidePosition = gyroSideOrigin;
            sidePosition.x += relativeAngles.y / 75f * 45f;
            gyroscopeSide.anchoredPosition = Vector2.Lerp(gyroscopeSide.anchoredPosition, sidePosition, smooth);
        }
        Vector2 planarAcceleration = Vector2.ClampMagnitude(
            new Vector2(accel.x, -accel.z) / gravityUnit,
            1f);
        float impact = Mathf.Clamp01(Mathf.Abs(gForce - 1f));
        float pulseScale = 1f + impact * .5f;
        float confinedDistance = dotDistance;
        if (accelerometerDot != null && accelerometerDot.parent is RectTransform dial)
        {
            float visualRadius = Mathf.Max(
                accelerometerDot.rect.width,
                accelerometerDot.rect.height) * .5f;
            if (accelerometerPulse != null)
            {
                visualRadius = Mathf.Max(
                    visualRadius,
                    Mathf.Max(accelerometerPulse.rect.width, accelerometerPulse.rect.height) * .5f * pulseScale);
            }

            float dialRadius = Mathf.Min(dial.rect.width, dial.rect.height) * .5f;
            confinedDistance = Mathf.Min(dotDistance, Mathf.Max(0f, dialRadius - visualRadius - 3f));
        }

        Vector2 accelerometerTarget = accelOrigin + planarAcceleration * confinedDistance;
        if (accelerometerDot != null)
        {
            accelerometerDot.anchoredPosition = Vector2.Lerp(
                accelerometerDot.anchoredPosition,
                accelerometerTarget,
                smooth);
        }

        if (accelerometerPulse != null)
        {
            accelerometerPulse.localScale = Vector3.Lerp(
                accelerometerPulse.localScale,
                Vector3.one * pulseScale,
                smooth);
            Image pulseImage = accelerometerPulse.GetComponent<Image>();
            if (pulseImage != null)
            {
                pulseImage.color = Color.Lerp(
                    new Color(0f, 1f, 1f, .18f),
                    new Color(1f, .35f, .08f, .5f),
                    impact);
            }
        }

        if (accelerometerGFill != null)
        {
            RectTransform fillRect = accelerometerGFill.rectTransform;
            Vector2 fillMax = fillRect.anchorMax;
            fillMax.y = Mathf.Clamp01(gForce * .5f);
            fillRect.anchorMax = fillMax;
            accelerometerGFill.color = Color.Lerp(
                Color.cyan,
                new Color(1f, .35f, .08f, 1f),
                impact);
        }
    }

    private void UpdateGyroscopeBias(Vector3 rawGyro, float gForce, float deltaTime)
    {
        float angularSpeed = rawGyro.magnitude / Mathf.Max(gyroUnitsPerDegree, 0.1f);
        bool stationary = angularSpeed < 3f && Mathf.Abs(gForce - 1f) < 0.08f;
        if (!stationary) return;

        if (!gyroBiasCalibrated)
        {
            gyroBiasAccumulator += rawGyro;
            gyroBiasSampleCount++;
            gyroBiasCalibrationTime += deltaTime;
            if (gyroBiasCalibrationTime >= gyroBiasCalibrationDuration && gyroBiasSampleCount > 0)
            {
                gyroBias = gyroBiasAccumulator / gyroBiasSampleCount;
                gyroBiasCalibrated = true;
            }
            return;
        }

        float adaptation = 1f - Mathf.Exp(-0.12f * deltaTime);
        gyroBias = Vector3.Lerp(gyroBias, rawGyro, adaptation);
    }

    private static Vector3 SignedEulerAngles(Quaternion rotation)
    {
        Vector3 angles = rotation.eulerAngles;
        angles.x = Mathf.DeltaAngle(0f, angles.x);
        angles.y = Mathf.DeltaAngle(0f, angles.y);
        angles.z = Mathf.DeltaAngle(0f, angles.z);
        return angles;
    }
}
