using System;
using System.Linq;
using System.Threading;
using HidSharp;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.DualShock;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class DualSenseCalibrationController : MonoBehaviour
{
    private enum CalibrationStep
    {
        Waiting,
        Corners,
        Centering,
        Range,
        Verifying,
        Review,
        Saved,
        Error
    }

    private static readonly Vector2[] CornerTargets =
    {
        new Vector2(-1f, 1f),
        new Vector2(1f, 1f),
        new Vector2(-1f, -1f),
        new Vector2(1f, -1f)
    };

    private static readonly string[] CornerNames =
    {
        "HAUT-GAUCHE",
        "HAUT-DROIT",
        "BAS-GAUCHE",
        "BAS-DROIT"
    };

    [Header("État")]
    [SerializeField] private Text connectionText;
    [SerializeField] private Text stepText;
    [SerializeField] private Text instructionText;
    [SerializeField] private Text resultText;
    [SerializeField] private Image progressFill;

    [Header("Stick gauche")]
    [SerializeField] private RectTransform leftStickDot;
    [SerializeField] private RectTransform leftTarget;
    [SerializeField] private Text leftValueText;
    [SerializeField] private Text leftCoverageText;
    [SerializeField] private Image[] leftCoverageSegments;

    [Header("Stick droit")]
    [SerializeField] private RectTransform rightStickDot;
    [SerializeField] private RectTransform rightTarget;
    [SerializeField] private Text rightValueText;
    [SerializeField] private Text rightCoverageText;
    [SerializeField] private Image[] rightCoverageSegments;

    [Header("Commandes")]
    [SerializeField] private Button primaryButton;
    [SerializeField] private Text primaryButtonText;
    [SerializeField] private Button secondaryButton;
    [SerializeField] private Text secondaryButtonText;
    [SerializeField] private Button backButton;
    [SerializeField] private GameObject saveConfirmationPanel;
    [SerializeField] private Button confirmSaveButton;
    [SerializeField] private Button cancelSaveButton;

    [Header("Réglages")]
    [SerializeField, Min(20f)] private float stickRadius = 142f;
    [SerializeField, Range(.5f, .95f)] private float cornerThreshold = .62f;
    [SerializeField, Range(.1f, 1.5f)] private float cornerHoldDuration = .55f;
    [SerializeField, Range(20, 36)] private int requiredCoverageSegments = 30;
    [SerializeField] private Color idleColor = new Color(.22f, .29f, .42f, 1f);
    [SerializeField] private Color activeColor = Color.cyan;
    [SerializeField] private Color successColor = new Color(.25f, 1f, .42f, 1f);
    [SerializeField] private Color errorColor = new Color(1f, .28f, .28f, 1f);

    private readonly bool[] leftCoverage = new bool[36];
    private readonly bool[] rightCoverage = new bool[36];
    private CalibrationStep currentStep = CalibrationStep.Waiting;
    private Gamepad gamepad;
    private HidDevice hidDevice;
    private HidStream hidStream;
    private int cornerIndex;
    private float cornerHoldTimer;
    private float nextConnectionRefresh;
    private bool centerSessionOpen;
    private bool rangeSessionOpen;
    private Vector2 leftMin;
    private Vector2 leftMax;
    private Vector2 rightMin;
    private Vector2 rightMax;
    private int centerSamplesTaken;
    private float centerStableTimer;
    private float nextCenterSampleTime;
    private Vector2 previousCenterLeft;
    private Vector2 previousCenterRight;
    private int centerPass;
    private bool centerPassCommitted;
    private float centerPassVerificationTimer;
    private Vector2 centerPassLeftSum;
    private Vector2 centerPassRightSum;
    private int centerPassVerificationSamples;
    private float verificationTimer;
    private Vector2 verificationLeftSum;
    private Vector2 verificationRightSum;
    private int verificationSamples;

    private const int RequiredCenterSamples = 12;
    private const int MaximumCenterPasses = 4;
    private const float CenterReleaseLimit = .35f;
    private const float CenterMotionLimit = .025f;
    private const float CenterStableDuration = .65f;
    private const float VerificationDuration = 1.5f;
    private const float IdealVerificationLimit = .015f;
    private const float AcceptableVerificationLimit = .035f;
    private const uint NvsLocked = 0x03030201;
    private const uint NvsPendingReboot = 0x15010100;

    private void OnEnable()
    {
        primaryButton.onClick.AddListener(OnPrimaryButton);
        secondaryButton.onClick.AddListener(RestartCalibration);
        backButton.onClick.AddListener(ReturnToTester);
        confirmSaveButton.onClick.AddListener(SavePermanently);
        cancelSaveButton.onClick.AddListener(HideSaveConfirmation);
        ResetInterface();
        RefreshConnection();
    }

    private void OnDisable()
    {
        primaryButton.onClick.RemoveListener(OnPrimaryButton);
        secondaryButton.onClick.RemoveListener(RestartCalibration);
        backButton.onClick.RemoveListener(ReturnToTester);
        confirmSaveButton.onClick.RemoveListener(SavePermanently);
        cancelSaveButton.onClick.RemoveListener(HideSaveConfirmation);
        CloseInterruptedSession();
        CloseHidStream();
    }

    private void Update()
    {
        if (Time.unscaledTime >= nextConnectionRefresh)
        {
            nextConnectionRefresh = Time.unscaledTime + .75f;
            RefreshConnection();
        }

        Gamepad activeGamepad = Gamepad.current;
        if (activeGamepad == null || !activeGamepad.added)
            activeGamepad = gamepad;
        if (activeGamepad != null && activeGamepad.added)
            gamepad = activeGamepad;

        Vector2 left = activeGamepad != null && activeGamepad.added
            ? activeGamepad.leftStick.ReadUnprocessedValue()
            : Vector2.zero;
        Vector2 right = activeGamepad != null && activeGamepad.added
            ? activeGamepad.rightStick.ReadUnprocessedValue()
            : Vector2.zero;
        UpdateStickVisual(leftStickDot, leftValueText, left);
        UpdateStickVisual(rightStickDot, rightValueText, right);

        if (currentStep == CalibrationStep.Corners) UpdateCornerCalibration(left, right);
        else if (currentStep == CalibrationStep.Centering) UpdateCenterCalibration(left, right);
        else if (currentStep == CalibrationStep.Range) UpdateRangeCalibration(left, right);
        else if (currentStep == CalibrationStep.Verifying) UpdateVerification(left, right);
    }

    private void RefreshConnection()
    {
        gamepad = Gamepad.current;
        if (gamepad == null || !gamepad.added)
            gamepad = Gamepad.all.OfType<DualSenseGamepadHID>().FirstOrDefault(pad => pad.added);
        if (gamepad == null || !gamepad.added)
            gamepad = Gamepad.all.LastOrDefault(pad => pad.added);

        bool usbAvailable = FindUsbDevice() != null;

        if (usbAvailable && gamepad != null)
        {
            connectionText.text = "DUALSENSE USB CONNECTÉE";
            connectionText.color = successColor;
            if (currentStep == CalibrationStep.Waiting || currentStep == CalibrationStep.Error)
                primaryButton.interactable = true;
        }
        else
        {
            connectionText.text = gamepad != null
                ? "CONNEXION USB REQUISE POUR CALIBRER"
                : "AUCUNE DUALSENSE USB DÉTECTÉE";
            connectionText.color = errorColor;
            if (currentStep == CalibrationStep.Waiting || currentStep == CalibrationStep.Error)
                primaryButton.interactable = false;
        }
    }

    private void UpdateStickVisual(RectTransform dot, Text valueText, Vector2 value)
    {
        Vector2 confined = Vector2.ClampMagnitude(value, 1f);
        dot.anchoredPosition = confined * stickRadius;
        valueText.text = $"X {value.x:+0.000;-0.000;+0.000}   Y {value.y:+0.000;-0.000;+0.000}";
    }

    private void OnPrimaryButton()
    {
        switch (currentStep)
        {
            case CalibrationStep.Waiting:
            case CalibrationStep.Error:
                StartCalibration();
                break;
            case CalibrationStep.Range:
                FinishRangeCalibration();
                break;
            case CalibrationStep.Review:
                ShowSaveConfirmation();
                break;
            case CalibrationStep.Saved:
                RestartCalibration();
                break;
        }
    }

    private void StartCalibration()
    {
        ResetMeasurements();
        resultText.text = string.Empty;
        saveConfirmationPanel.SetActive(false);

        try
        {
            OpenHidStream();
            currentStep = CalibrationStep.Corners;
            cornerIndex = 0;
            cornerHoldTimer = 0f;
            SetTarget(CornerTargets[0]);
            primaryButton.interactable = false;
            secondaryButton.gameObject.SetActive(false);
            backButton.interactable = false;
            UpdateCornerInstruction();
        }
        catch (Exception exception)
        {
            ShowError(exception.Message);
        }
    }

    private void UpdateCornerCalibration(Vector2 left, Vector2 right)
    {
        Vector2 target = CornerTargets[cornerIndex];
        bool leftReady = ReachesCorner(left, target);
        bool rightReady = ReachesCorner(right, target);

        if (leftReady && rightReady) cornerHoldTimer += Time.unscaledDeltaTime;
        else cornerHoldTimer = Mathf.Max(0f, cornerHoldTimer - Time.unscaledDeltaTime * 2f);

        progressFill.fillAmount = (cornerIndex + Mathf.Clamp01(cornerHoldTimer / cornerHoldDuration)) / CornerTargets.Length;
        if (cornerHoldTimer < cornerHoldDuration) return;

        cornerHoldTimer = 0f;
        cornerIndex++;
        if (cornerIndex < CornerTargets.Length)
        {
            SetTarget(CornerTargets[cornerIndex]);
            UpdateCornerInstruction();
            return;
        }

        BeginCenterCalibration();
    }

    private bool ReachesCorner(Vector2 value, Vector2 target)
    {
        Vector2 direction = target.normalized;
        float directionalTravel = Vector2.Dot(value, direction);
        float minimumAxisTravel = cornerThreshold * .55f;
        return directionalTravel >= cornerThreshold &&
               value.x * target.x >= minimumAxisTravel &&
               value.y * target.y >= minimumAxisTravel;
    }

    private void BeginCenterCalibration()
    {
        currentStep = CalibrationStep.Centering;
        centerPass = 1;
        ResetCenterPass();
        HideTargets();
    }

    private void ResetCenterPass()
    {
        centerSamplesTaken = 0;
        centerStableTimer = 0f;
        previousCenterLeft = previousCenterRight = Vector2.zero;
        centerPassCommitted = false;
        centerPassVerificationTimer = 0f;
        centerPassLeftSum = centerPassRightSum = Vector2.zero;
        centerPassVerificationSamples = 0;
        stepText.text = $"ÉTAPE 2 / 3  •  CENTRAGE PRÉCIS  •  PASSE {centerPass} / {MaximumCenterPasses}";
        instructionText.text = "Relâche complètement LES DEUX sticks et ne les touche plus.";
        resultText.text = "Le centrage démarre automatiquement dès que les valeurs brutes sont stables.";
        progressFill.fillAmount = 0f;
    }

    private void UpdateCenterCalibration(Vector2 left, Vector2 right)
    {
        if (centerPassCommitted)
        {
            UpdateCenterPassVerification(left, right);
            return;
        }

        bool released = left.magnitude <= CenterReleaseLimit && right.magnitude <= CenterReleaseLimit;
        bool stable = Vector2.Distance(left, previousCenterLeft) <= CenterMotionLimit &&
                      Vector2.Distance(right, previousCenterRight) <= CenterMotionLimit;
        previousCenterLeft = left;
        previousCenterRight = right;

        if (!released || !stable)
        {
            centerStableTimer = 0f;
            resultText.text = "Attente : relâche les sticks et laisse la manette immobile.";
            return;
        }

        centerStableTimer += Time.unscaledDeltaTime;
        if (centerStableTimer < CenterStableDuration)
        {
            progressFill.fillAmount = centerStableTimer / CenterStableDuration * .15f;
            return;
        }

        try
        {
            if (!centerSessionOpen)
            {
                if (!CalibrationCommand(1, 1, 1))
                {
                    TryCloseStaleCenterSession();
                    if (!CalibrationCommand(1, 1, 1))
                        throw new InvalidOperationException("La manette refuse le démarrage du centrage.");
                }

                centerSessionOpen = true;
                nextCenterSampleTime = Time.unscaledTime;
            }

            if (centerSamplesTaken < RequiredCenterSamples && Time.unscaledTime >= nextCenterSampleTime)
            {
                if (!CalibrationCommand(3, 1, 1))
                    throw new InvalidOperationException("Échantillonnage du centre refusé.");

                centerSamplesTaken++;
                nextCenterSampleTime = Time.unscaledTime + .08f;
                progressFill.fillAmount = .15f + centerSamplesTaken / (float)RequiredCenterSamples * .85f;
                resultText.text = $"Mesure du centre : {centerSamplesTaken} / {RequiredCenterSamples}";
            }

            if (centerSamplesTaken < RequiredCenterSamples) return;
            if (!CalibrationCommand(2, 1, 2))
                throw new InvalidOperationException("Impossible de valider le centre des joysticks.");

            centerSessionOpen = false;
            centerPassCommitted = true;
            centerPassVerificationTimer = 0f;
            centerPassLeftSum = centerPassRightSum = Vector2.zero;
            centerPassVerificationSamples = 0;
            resultText.text = $"Vérification de la passe {centerPass}…";
        }
        catch (Exception exception)
        {
            ShowError(exception.Message);
        }
    }

    private void UpdateCenterPassVerification(Vector2 left, Vector2 right)
    {
        if (left.magnitude > CenterReleaseLimit || right.magnitude > CenterReleaseLimit)
        {
            centerPassVerificationTimer = 0f;
            centerPassLeftSum = centerPassRightSum = Vector2.zero;
            centerPassVerificationSamples = 0;
            resultText.text = "Relâche les sticks pour vérifier le centrage.";
            return;
        }

        centerPassVerificationTimer += Time.unscaledDeltaTime;
        if (centerPassVerificationTimer < .3f) return;

        centerPassLeftSum += left;
        centerPassRightSum += right;
        centerPassVerificationSamples++;
        if (centerPassVerificationTimer < 1.2f || centerPassVerificationSamples == 0) return;

        Vector2 leftAverage = centerPassLeftSum / centerPassVerificationSamples;
        Vector2 rightAverage = centerPassRightSum / centerPassVerificationSamples;
        float worstOffset = Mathf.Max(leftAverage.magnitude, rightAverage.magnitude);

        if (worstOffset <= IdealVerificationLimit)
        {
            BeginRangeCalibration();
            return;
        }

        if (centerPass < MaximumCenterPasses)
        {
            centerPass++;
            ResetCenterPass();
            resultText.text = $"Centrage encore à {worstOffset * 100f:0.0} % : nouvelle passe automatique.";
            return;
        }

        if (worstOffset <= AcceptableVerificationLimit)
        {
            resultText.text = $"Centrage acceptable à {worstOffset * 100f:0.0} %. Passage au réglage de la course.";
            BeginRangeCalibration();
            return;
        }

        currentStep = CalibrationStep.Error;
        stepText.text = "CENTRAGE IMPOSSIBLE";
        instructionText.text = "Quatre passes n’ont pas permis de recentrer suffisamment les sticks.";
        resultText.text = $"Gauche {leftAverage.magnitude * 100f:0.0} %  •  Droite {rightAverage.magnitude * 100f:0.0} %";
        resultText.color = errorColor;
        primaryButtonText.text = "RECOMMENCER";
        primaryButton.interactable = true;
        backButton.interactable = true;
        CloseHidStream();
    }

    private void BeginRangeCalibration()
    {
        if (!CalibrationCommand(1, 2, 1)) throw new InvalidOperationException("Impossible de démarrer la calibration de la plage.");
        rangeSessionOpen = true;
        currentStep = CalibrationStep.Range;
        HideTargets();
        stepText.text = "ÉTAPE 3 / 3  •  PLAGE DE MOUVEMENT";
        instructionText.text = "Fais plusieurs rotations complètes avec LES DEUX sticks, lentement, en restant contre le bord.";
        resultText.text = "Les segments cyan confirment les zones correctement parcourues.";
        primaryButtonText.text = "VALIDER LA PLAGE";
        primaryButton.interactable = false;
        progressFill.fillAmount = 0f;
    }

    private void UpdateRangeCalibration(Vector2 left, Vector2 right)
    {
        RecordCoverage(left, leftCoverage);
        RecordCoverage(right, rightCoverage);
        leftMin = Vector2.Min(leftMin, left);
        leftMax = Vector2.Max(leftMax, left);
        rightMin = Vector2.Min(rightMin, right);
        rightMax = Vector2.Max(rightMax, right);

        int leftCount = leftCoverage.Count(value => value);
        int rightCount = rightCoverage.Count(value => value);
        UpdateCoverageVisual(leftCoverage, leftCoverageSegments);
        UpdateCoverageVisual(rightCoverage, rightCoverageSegments);
        leftCoverageText.text = $"COUVERTURE  {Mathf.RoundToInt(leftCount / 36f * 100f)} %";
        rightCoverageText.text = $"COUVERTURE  {Mathf.RoundToInt(rightCount / 36f * 100f)} %";
        progressFill.fillAmount = Mathf.Min(leftCount, rightCount) / (float)requiredCoverageSegments;

        bool extremesReached = HasFullAxisTravel(leftMin, leftMax) && HasFullAxisTravel(rightMin, rightMax);
        primaryButton.interactable = leftCount >= requiredCoverageSegments && rightCount >= requiredCoverageSegments && extremesReached;
    }

    private static void RecordCoverage(Vector2 value, bool[] coverage)
    {
        if (value.magnitude < .72f) return;
        float angle = Mathf.Atan2(value.y, value.x) * Mathf.Rad2Deg;
        if (angle < 0f) angle += 360f;
        coverage[Mathf.Clamp(Mathf.FloorToInt(angle / 10f), 0, 35)] = true;
    }

    private static bool HasFullAxisTravel(Vector2 min, Vector2 max)
    {
        return min.x <= -.72f && min.y <= -.72f && max.x >= .72f && max.y >= .72f;
    }

    private void UpdateCoverageVisual(bool[] coverage, Image[] segments)
    {
        int count = Mathf.Min(coverage.Length, segments.Length);
        for (int i = 0; i < count; i++) segments[i].color = coverage[i] ? activeColor : idleColor;
    }

    private void FinishRangeCalibration()
    {
        try
        {
            if (!CalibrationCommand(2, 2, 2, true)) throw new InvalidOperationException("Impossible de valider la plage des joysticks.");
            rangeSessionOpen = false;
            BeginVerification();
        }
        catch (Exception exception)
        {
            ShowError(exception.Message);
        }
    }

    private void BeginVerification()
    {
        currentStep = CalibrationStep.Verifying;
        verificationTimer = 0f;
        verificationLeftSum = verificationRightSum = Vector2.zero;
        verificationSamples = 0;
        stepText.text = "VÉRIFICATION DU CENTRAGE BRUT";
        instructionText.text = "Relâche complètement les deux sticks pendant la mesure.";
        resultText.text = "L’enregistrement restera bloqué si le centrage mesuré n’est pas correct.";
        primaryButton.interactable = false;
        backButton.interactable = false;
        progressFill.fillAmount = 0f;
    }

    private void UpdateVerification(Vector2 left, Vector2 right)
    {
        if (left.magnitude > CenterReleaseLimit || right.magnitude > CenterReleaseLimit)
        {
            verificationTimer = 0f;
            verificationLeftSum = verificationRightSum = Vector2.zero;
            verificationSamples = 0;
            resultText.text = "Mouvement détecté : relâche complètement les sticks.";
            return;
        }

        verificationTimer += Time.unscaledDeltaTime;
        progressFill.fillAmount = Mathf.Clamp01(verificationTimer / VerificationDuration);
        if (verificationTimer < .35f) return;

        verificationLeftSum += left;
        verificationRightSum += right;
        verificationSamples++;
        if (verificationTimer < VerificationDuration || verificationSamples == 0) return;

        Vector2 leftAverage = verificationLeftSum / verificationSamples;
        Vector2 rightAverage = verificationRightSum / verificationSamples;
        float worstOffset = Mathf.Max(leftAverage.magnitude, rightAverage.magnitude);

        if (worstOffset <= AcceptableVerificationLimit)
        {
            currentStep = CalibrationStep.Review;
            stepText.text = "CALIBRATION TEMPORAIRE VÉRIFIÉE";
            instructionText.text = "Le centrage brut est correct. Tu peux maintenant enregistrer dans la manette.";
            resultText.text = $"Gauche {leftAverage.magnitude * 100f:0.0} %  •  Droite {rightAverage.magnitude * 100f:0.0} %";
            resultText.color = successColor;
            primaryButtonText.text = "ENREGISTRER DANS LA MANETTE";
            primaryButton.interactable = true;
            secondaryButtonText.text = "RECOMMENCER";
            secondaryButton.gameObject.SetActive(true);
            backButton.interactable = true;
            progressFill.fillAmount = 1f;
            return;
        }

        currentStep = CalibrationStep.Error;
        stepText.text = "CALIBRATION REFUSÉE";
        instructionText.text = "Le contrôle brut détecte encore un décentrage trop important.";
        resultText.text = $"Gauche {leftAverage.magnitude * 100f:0.0} %  •  Droite {rightAverage.magnitude * 100f:0.0} % — recommence sans toucher les sticks pendant le centrage.";
        resultText.color = errorColor;
        primaryButtonText.text = "RECOMMENCER";
        primaryButton.interactable = true;
        secondaryButton.gameObject.SetActive(false);
        backButton.interactable = true;
        CloseHidStream();
    }

    private void ShowSaveConfirmation()
    {
        saveConfirmationPanel.SetActive(true);
    }

    private void HideSaveConfirmation()
    {
        saveConfirmationPanel.SetActive(false);
    }

    private void SavePermanently()
    {
        saveConfirmationPanel.SetActive(false);
        try
        {
            EnsureHidStream();
            SendFeature(0x80, 3, 2, 101, 50, 64, 12);
            ReceiveFeature(0x81);
            Thread.Sleep(80);
            SendFeature(0x80, 3, 1);
            ReceiveFeature(0x81);
            Thread.Sleep(120);

            uint nvsStatus = QueryNvsStatus();
            if (nvsStatus != NvsLocked && nvsStatus != NvsPendingReboot)
                throw new InvalidOperationException($"Réponse NVS non confirmée : 0x{nvsStatus:X8}");

            currentStep = CalibrationStep.Saved;
            stepText.text = "CALIBRATION ENREGISTRÉE";
            instructionText.text = "Les nouvelles valeurs sont maintenant conservées dans la mémoire de la DualSense.";
            resultText.text = nvsStatus == NvsPendingReboot
                ? "Écriture NVS acceptée. Débranche puis rebranche la manette avant le test final."
                : "Écriture NVS confirmée. Débranche puis rebranche la manette pour confirmer la persistance.";
            resultText.color = successColor;
            primaryButtonText.text = "RECOMMENCER";
            primaryButton.interactable = true;
            secondaryButton.gameObject.SetActive(false);
            backButton.interactable = true;
            CloseHidStream();
        }
        catch (Exception exception)
        {
            ShowError("Échec de l’enregistrement permanent : " + exception.Message);
        }
    }

    private void RestartCalibration()
    {
        CloseInterruptedSession();
        CloseHidStream();
        ResetInterface();
        RefreshConnection();
    }

    private void ReturnToTester()
    {
        if (centerSessionOpen || rangeSessionOpen) return;
        SceneManager.LoadScene("DualSenseTester");
    }

    private void ResetInterface()
    {
        currentStep = CalibrationStep.Waiting;
        centerSessionOpen = false;
        rangeSessionOpen = false;
        stepText.text = "CALIBRATION MATÉRIELLE DES JOYSTICKS";
        instructionText.text = "Branche une DualSense standard en USB, puis démarre la procédure guidée.";
        resultText.text = "La calibration reste temporaire jusqu’à la confirmation de l’enregistrement.";
        resultText.color = new Color(.7f, .76f, .86f, 1f);
        primaryButtonText.text = "DÉMARRER LA CALIBRATION";
        primaryButton.interactable = false;
        secondaryButton.gameObject.SetActive(false);
        backButton.interactable = true;
        saveConfirmationPanel.SetActive(false);
        progressFill.fillAmount = 0f;
        HideTargets();
        ResetMeasurements();
    }

    private void ResetMeasurements()
    {
        Array.Clear(leftCoverage, 0, leftCoverage.Length);
        Array.Clear(rightCoverage, 0, rightCoverage.Length);
        leftMin = rightMin = Vector2.one;
        leftMax = rightMax = -Vector2.one;
        centerSamplesTaken = 0;
        centerStableTimer = 0f;
        centerPass = 0;
        centerPassCommitted = false;
        centerPassVerificationTimer = 0f;
        centerPassLeftSum = centerPassRightSum = Vector2.zero;
        centerPassVerificationSamples = 0;
        verificationTimer = 0f;
        verificationLeftSum = verificationRightSum = Vector2.zero;
        verificationSamples = 0;
        leftCoverageText.text = "COUVERTURE  0 %";
        rightCoverageText.text = "COUVERTURE  0 %";
        UpdateCoverageVisual(leftCoverage, leftCoverageSegments);
        UpdateCoverageVisual(rightCoverage, rightCoverageSegments);
    }

    private void UpdateCornerInstruction()
    {
        stepText.text = $"ÉTAPE 1 / 3  •  POSITION {cornerIndex + 1} / 4";
        instructionText.text = $"Place LES DEUX sticks en {CornerNames[cornerIndex]} et maintiens-les sur la cible cyan.";
        resultText.text = "Cette étape vérifie la course. Le centrage réel sera mesuré ensuite, sticks relâchés.";
    }

    private void SetTarget(Vector2 target)
    {
        leftTarget.gameObject.SetActive(true);
        rightTarget.gameObject.SetActive(true);
        float reachableRadius = Mathf.Clamp(cornerThreshold + .22f, .80f, .88f);
        Vector2 reachablePosition = target.normalized * stickRadius * reachableRadius;
        leftTarget.anchoredPosition = reachablePosition;
        rightTarget.anchoredPosition = reachablePosition;
    }

    private void HideTargets()
    {
        leftTarget.gameObject.SetActive(false);
        rightTarget.gameObject.SetActive(false);
    }

    private void ShowError(string message)
    {
        currentStep = CalibrationStep.Error;
        stepText.text = "CALIBRATION INTERROMPUE";
        instructionText.text = message;
        resultText.text = "Vérifie le câble USB, puis recommence.";
        resultText.color = errorColor;
        primaryButtonText.text = "RÉESSAYER";
        primaryButton.interactable = FindUsbDevice() != null && gamepad != null;
        secondaryButton.gameObject.SetActive(false);
        backButton.interactable = true;
        CloseInterruptedSession();
        CloseHidStream();
    }

    private HidDevice FindUsbDevice()
    {
        return DeviceList.Local.GetHidDevices(0x054C, 0x0CE6)
            .Where(device => device.GetMaxInputReportLength() >= 64 && device.GetMaxInputReportLength() < 78)
            .OrderByDescending(device => device.GetMaxFeatureReportLength())
            .FirstOrDefault(device => device.GetMaxFeatureReportLength() >= 64);
    }

    private void OpenHidStream()
    {
        CloseHidStream();
        hidDevice = FindUsbDevice();
        if (hidDevice == null) throw new InvalidOperationException("DualSense USB introuvable. Le Bluetooth ne permet pas cette calibration.");
        if (!hidDevice.TryOpen(out hidStream)) throw new InvalidOperationException("Windows refuse l’accès HID à la DualSense.");
        hidStream.ReadTimeout = 1000;
        hidStream.WriteTimeout = 1000;
    }

    private void EnsureHidStream()
    {
        if (hidStream == null || !hidStream.CanWrite) OpenHidStream();
    }

    private bool CalibrationCommand(byte operation, byte target, byte expectedStatus, bool tolerateAlreadyClosed = false)
    {
        EnsureHidStream();
        SendFeature(0x82, operation, 1, target);
        byte[] response = ReceiveFeature(0x83);
        bool identityMatches = response.Length > 3 && response[0] == 0x83 && response[1] == 1 && response[2] == target;
        return identityMatches && (response[3] == expectedStatus || tolerateAlreadyClosed && response[3] == 3);
    }

    private void SendFeature(byte reportId, params byte[] payload)
    {
        int length = Mathf.Max(hidDevice.GetMaxFeatureReportLength(), payload.Length + 1);
        byte[] report = new byte[length];
        report[0] = reportId;
        Buffer.BlockCopy(payload, 0, report, 1, payload.Length);
        hidStream.SetFeature(report);
    }

    private byte[] ReceiveFeature(byte reportId)
    {
        byte[] report = new byte[Mathf.Max(64, hidDevice.GetMaxFeatureReportLength())];
        report[0] = reportId;
        hidStream.GetFeature(report);
        return report;
    }

    private uint QueryNvsStatus()
    {
        SendFeature(0x80, 3, 3);
        byte[] response = ReceiveFeature(0x81);
        if (response.Length < 5) throw new InvalidOperationException("Réponse NVS trop courte.");
        return (uint)(response[1] << 24 | response[2] << 16 | response[3] << 8 | response[4]);
    }

    private void TryCloseStaleCenterSession()
    {
        try { CalibrationCommand(2, 1, 2, true); }
        catch { }
    }

    private void CloseInterruptedSession()
    {
        try
        {
            if (rangeSessionOpen) CalibrationCommand(2, 2, 2, true);
            else if (centerSessionOpen) CalibrationCommand(2, 1, 2, true);
        }
        catch { }
        finally
        {
            rangeSessionOpen = false;
            centerSessionOpen = false;
        }
    }

    private void CloseHidStream()
    {
        hidStream?.Dispose();
        hidStream = null;
        hidDevice = null;
    }
}
