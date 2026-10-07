using System;
using UnityEngine;
using UnityEngine.Events;
using UnitEye;

/// <summary>
/// Tracks which "screen" (a rectangular region of the display) the player is looking at,
/// using UnitEye's webcam eye tracking. Fires events when the player looks at a screen,
/// looks away from it, looks back at it, and when they blink.
///
/// Setup: put the UnitEye prefab in the scene (and calibrate it), then add this component
/// to any GameObject and wire up the events in the Inspector.
/// </summary>
public class ScreenGazeTracker : MonoBehaviour
{
    [Serializable]
    public class FloatEvent : UnityEvent<float> { }

    [Serializable]
    public class ScreenChangedEvent : UnityEvent<string, string> { }

    [Serializable]
    public class GazeScreen
    {
        public string id = "Screen";

        [Tooltip("Normalized area of the display. (0,0) is the top-left corner, (1,1) the bottom-right.")]
        public Rect area = new Rect(0f, 0f, 0.5f, 1f);

        [Tooltip("Player starts looking at this screen.")]
        public UnityEvent onLookAt = new UnityEvent();

        [Tooltip("Player stops looking at this screen. Argument: seconds they looked at it.")]
        public FloatEvent onLookAway = new FloatEvent();

        [Tooltip("Player looks at this screen again after having looked away. Argument: seconds they were away.")]
        public FloatEvent onLookBack = new FloatEvent();

        public bool IsLookedAt { get; internal set; }
        public bool HasBeenSeen { get; internal set; }
        public float TotalLookTime { get; internal set; }

        internal AOIBox aoi;
        internal float lookStartTime;
        internal float lookEndTime;
    }

    [Header("Screens")]
    public GazeScreen[] screens =
    {
        new GazeScreen { id = "Left", area = new Rect(0f, 0f, 0.5f, 1f) },
        new GazeScreen { id = "Right", area = new Rect(0.5f, 0f, 0.5f, 1f) },
    };

    [Tooltip("Draw the screen areas using UnitEye's AOI visualizer.")]
    public bool visualizeAreas = true;

    [Header("Filtering")]
    [Tooltip("Gaze must stay on a new target this long before it counts. Webcam gaze is noisy, so this prevents flicker.")]
    public float dwellTime = 0.2f;

    [Tooltip("Face detection score below which the player is treated as not looking at anything.")]
    [Range(0f, 1f)] public float userPresentThreshold = 0.5f;

    [Header("Blinking")]
    [Tooltip("Eyes closed for longer than this counts as 'eyes closed', not a blink.")]
    public float maxBlinkDuration = 0.5f;

    [Header("Global events")]
    [Tooltip("Fired when the focused screen changes. Arguments: previous id, new id (empty string = nothing).")]
    public ScreenChangedEvent onScreenChanged = new ScreenChangedEvent();

    [Tooltip("Player is not looking at any screen (looked off, left the camera, etc.).")]
    public UnityEvent onLookAwayFromAll = new UnityEvent();

    [Tooltip("Eyes just closed.")]
    public UnityEvent onEyesClosed = new UnityEvent();

    [Tooltip("A blink finished. Argument: blink duration in seconds.")]
    public FloatEvent onBlink = new FloatEvent();

    [Tooltip("Eyes reopened after being closed longer than Max Blink Duration. Argument: seconds closed.")]
    public FloatEvent onEyesReopened = new FloatEvent();

    public GazeScreen CurrentScreen { get; private set; }
    public string CurrentScreenId => CurrentScreen != null ? CurrentScreen.id : string.Empty;
    public bool EyesClosed { get; private set; }
    public int BlinkCount { get; private set; }

    GazeScreen _candidate;
    float _candidateSince;
    float _eyesClosedSince;

    void Start()
    {
        var aoiManager = UnitEyeAPI.GetAOIManagerInstance();
        foreach (var screen in screens)
        {
            var a = screen.area;
            screen.aoi = new AOIBox("ScreenGaze_" + screen.id,
                new Vector2(a.xMin, a.yMin), new Vector2(a.xMax, a.yMax),
                false, true, visualizeAreas);
            aoiManager.AddAOI(screen.aoi);
        }
    }

    void OnDestroy()
    {
        // UnitEye may already be gone when the scene unloads
        try
        {
            foreach (var screen in screens)
                if (screen.aoi != null) UnitEyeAPI.RemoveAOI(screen.aoi);
        }
        catch (InvalidOperationException) { }
    }

    void Update()
    {
        UpdateBlink();

        // Gaze is meaningless while the eyes are closed, so hold the current state
        if (EyesClosed) return;

        UpdateFocus(FindLookedAtScreen());
    }

    void UpdateBlink()
    {
        bool closed = UnitEyeAPI.IsUserPresent(userPresentThreshold) && UnitEyeAPI.IsBlinking();

        if (closed && !EyesClosed)
        {
            EyesClosed = true;
            _eyesClosedSince = Time.time;
            onEyesClosed.Invoke();
        }
        else if (!closed && EyesClosed)
        {
            EyesClosed = false;
            float duration = Time.time - _eyesClosedSince;
            if (duration <= maxBlinkDuration)
            {
                BlinkCount++;
                onBlink.Invoke(duration);
            }
            else
            {
                onEyesReopened.Invoke(duration);
            }
        }
    }

    GazeScreen FindLookedAtScreen()
    {
        if (!UnitEyeAPI.IsUserPresent(userPresentThreshold) || UnitEyeAPI.IsGazeOffscreen())
            return null;

        // UnitEye's GUI coordinates have (0,0) at the top-left, same as our normalized areas
        Vector2 gaze = UnitEyeAPI.GetGazeLocationInGUI();
        var point = new Vector2(gaze.x / Screen.width, gaze.y / Screen.height);

        foreach (var screen in screens)
            if (screen.aoi.CheckAOI(point)) return screen;

        return null;
    }

    void UpdateFocus(GazeScreen target)
    {
        if (target == CurrentScreen)
        {
            _candidate = target;
            return;
        }

        // Require the gaze to settle on the new target before switching
        if (target != _candidate)
        {
            _candidate = target;
            _candidateSince = Time.time;
            return;
        }
        if (Time.time - _candidateSince < dwellTime) return;

        SwitchTo(target);
    }

    void SwitchTo(GazeScreen next)
    {
        var previous = CurrentScreen;
        // Backdate to when the gaze actually moved, not when the dwell finished
        float switchTime = _candidateSince;

        if (previous != null)
        {
            float lookedFor = switchTime - previous.lookStartTime;
            previous.IsLookedAt = false;
            previous.TotalLookTime += lookedFor;
            previous.lookEndTime = switchTime;
            previous.onLookAway.Invoke(lookedFor);
        }

        CurrentScreen = next;

        if (next != null)
        {
            next.IsLookedAt = true;
            next.lookStartTime = switchTime;
            if (next.HasBeenSeen)
                next.onLookBack.Invoke(switchTime - next.lookEndTime);
            next.HasBeenSeen = true;
            next.onLookAt.Invoke();
        }
        else
        {
            onLookAwayFromAll.Invoke();
        }

        onScreenChanged.Invoke(previous != null ? previous.id : string.Empty, CurrentScreenId);
    }
}
