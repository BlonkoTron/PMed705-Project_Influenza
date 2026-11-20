using Mediapipe.Unity.FaceMesh;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Raises UnityEvents when the real-life user turns their head away from the screen.
/// Polls FaceMeshSolution.HeadYaw / HeadPitch (radians, from the facial transformation matrix).
///
/// The head pose is compared against a calibrated "looking at the screen" baseline, so it does not
/// matter what sign or zero-offset convention the matrix pose uses.
/// </summary>
public class LookAwayDetector : MonoBehaviour
{
    public static LookAwayDetector Instance { get; private set; }

    public FaceMeshSolution faceMesh;

    [Header("Thresholds (degrees away from the calibrated forward direction)")]
    [Tooltip("Left/right head turn that counts as looking away.")]
    public float yawThresholdDeg = 30f;
    public bool detectPitch = false;
    [Tooltip("Up/down head tilt that counts as looking away.")]
    public float pitchThresholdDeg = 25f;

    [Header("Timing")]
    [Tooltip("Seconds the user must stay turned before onLookAway fires.")]
    public float lookAwayDelay = 0.3f;
    [Tooltip("Seconds the user must face the screen again before onLookBack fires.")]
    public float lookBackDelay = 0.2f;
    [Tooltip("Treat 'no face detected' (e.g. turned fully sideways) as looking away.")]
    public bool noFaceCountsAsAway = true;
    [Range(0.01f, 1f)] public float smoothing = 0.4f;

    [Header("Calibration")]
    [Tooltip("Automatically calibrate the first time a face is seen. The user should look at the screen.")]
    public bool autoCalibrate = true;
    [Tooltip("Seconds of face data averaged to find the 'looking at screen' pose.")]
    public float calibrationDuration = 1.5f;

    public bool IsLookingAway { get; private set; }
    public bool IsCalibrated { get; private set; }
    public float YawOffsetDeg { get; private set; }
    public float PitchOffsetDeg { get; private set; }

    private bool _calibrating;
    private float _calibTimer;
    private int _calibCount;
    private float _refYaw, _refPitch;       // first calibration sample (angle-wrap safe averaging)
    private float _sumYawDelta, _sumPitchDelta;
    private float _baseYaw, _basePitch;

    private bool _smoothInit;
    private float _awayTimer, _backTimer;
    public float timeSpentLooking;

    private void Awake()
    {
        if (Instance == null) { Instance = this; }
    }

    private void Reset()
    {
        faceMesh = FindFirstObjectByType<FaceMeshSolution>();
    }

    /// <summary>Start (re)calibration. Have the user look at the screen. Also available from the component's context menu.</summary>
    [ContextMenu("Calibrate Now")]
    public void Calibrate()
    {
        _calibrating = true;
        IsCalibrated = false;
        _calibTimer = 0f;
        _calibCount = 0;
        _sumYawDelta = _sumPitchDelta = 0f;
    }

    private void Update()
    {
        if (faceMesh == null) return;

        if (!faceMesh.IsFaceDetected)
        {
            _smoothInit = false;
            if (IsCalibrated && noFaceCountsAsAway) Evaluate(true);
            return;
        }

        float yaw = faceMesh.HeadYaw * Mathf.Rad2Deg;
        float pitch = faceMesh.HeadPitch * Mathf.Rad2Deg;

        if (!IsCalibrated)
        {
            if (!_calibrating)
            {
                if (!autoCalibrate) return;
                Calibrate();
            }
            AccumulateCalibration(yaw, pitch);
            return;
        }

        float dYaw = Mathf.Abs(Mathf.DeltaAngle(_baseYaw, yaw));
        float dPitch = Mathf.Abs(Mathf.DeltaAngle(_basePitch, pitch));

        if (!_smoothInit)
        {
            YawOffsetDeg = dYaw;
            PitchOffsetDeg = dPitch;
            _smoothInit = true;
        }
        else
        {
            YawOffsetDeg = Mathf.Lerp(YawOffsetDeg, dYaw, smoothing);
            PitchOffsetDeg = Mathf.Lerp(PitchOffsetDeg, dPitch, smoothing);
        }

        if (IsLookingAway)
        {
            timeSpentLooking += Time.deltaTime;
        }


        bool away = YawOffsetDeg > yawThresholdDeg || (detectPitch && PitchOffsetDeg > pitchThresholdDeg);
        Evaluate(away);
    }

    private void AccumulateCalibration(float yaw, float pitch)
    {
        if (_calibCount == 0)
        {
            _refYaw = yaw;
            _refPitch = pitch;
        }
        _sumYawDelta += Mathf.DeltaAngle(_refYaw, yaw);
        _sumPitchDelta += Mathf.DeltaAngle(_refPitch, pitch);
        _calibCount++;
        _calibTimer += Time.deltaTime;

        if (_calibTimer >= calibrationDuration && _calibCount > 0)
        {
            _baseYaw = _refYaw + _sumYawDelta / _calibCount;
            _basePitch = _refPitch + _sumPitchDelta / _calibCount;
            _calibrating = false;
            IsCalibrated = true;
            _smoothInit = false;
            IsLookingAway = false;
            _awayTimer = _backTimer = 0f;
        }
    }

    private void Evaluate(bool away)
    {
        if (away)
        {
            _backTimer = 0f;
            _awayTimer += Time.deltaTime;
            if (!IsLookingAway && _awayTimer >= lookAwayDelay)
            {
                IsLookingAway = true;
                GameManager.instance.LookAtCam?.Invoke();
                GameManager.instance.numberOfSwitchingScreens++;
                Debug.Log("IsLookingAway = " + IsLookingAway);
            }
        }
        else
        {
            _awayTimer = 0f;
            _backTimer += Time.deltaTime;
            if (IsLookingAway && _backTimer >= lookBackDelay)
            {
                IsLookingAway = false;
                GameManager.instance.LookAtTerminal?.Invoke();
                GameManager.instance.numberOfSwitchingScreens++;
                Debug.Log("IsLookingAway = " + IsLookingAway);
            }
        }
    }


}
