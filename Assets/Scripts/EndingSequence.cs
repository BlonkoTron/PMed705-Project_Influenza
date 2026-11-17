using System;
using UnityEngine;
using UnityEngine.Events;

public class EndingSequence : MonoBehaviour
{
    [Serializable]
    public class Entry
    {
        public GameObject target;

        [Tooltip("Seconds after the timer starts at which the object is enabled.")]
        public float enableAt;

        [Tooltip("Seconds after the timer starts at which the object is disabled again. -1 = stays on.")]
        public float disableAt = -1f;
    }

    [SerializeField] private Entry[] entries;

    [Header("Behaviour")]
    [Tooltip("Disable all targets at startup until the timer reaches their Enable At time.")]
    [SerializeField] private bool hideTargetsUntilTimerStarts = true;
    [SerializeField] private bool useUnscaledTime = false;
    [SerializeField] private bool loop = false;

    [Header("Events")]
    public UnityEvent onTimerStarted;
    public UnityEvent onTimerFinished;

    public bool IsRunning { get; private set; }
    public float Elapsed { get; private set; }

    private float totalDuration;

    private void OnEnable()
    {
        if (GameManager.instance != null) GameManager.instance.EndGameSequence.AddListener(StartTimer);

    }

    private void OnDisable()
    {
        if (GameManager.instance != null) GameManager.instance.EndGameSequence.RemoveListener(StartTimer);
    }
    private void Awake()
    {
        totalDuration = CalculateDuration();
        if (hideTargetsUntilTimerStarts) ApplyState(0f, forceOffBeforeStart: true);
    }

    private void Update()
    {
        if (!IsRunning) return;

        Elapsed += useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
        ApplyState(Elapsed);

        if (Elapsed >= totalDuration)
        {
            onTimerFinished?.Invoke();

            if (loop) Elapsed = 0f;
            else IsRunning = false;
        }
    }

    // ---- Hook these up to UnityEvents (Button OnClick, trigger events, etc.) ----

    /// <summary>Starts the timer from zero.</summary>
    public void StartTimer()
    {
        Elapsed = 0f;
        IsRunning = true;
        ApplyState(0f);
        onTimerStarted?.Invoke();
    }

    /// <summary>Pauses the timer; targets stay as they are.</summary>
    public void PauseTimer() => IsRunning = false;

    /// <summary>Continues a paused timer.</summary>
    public void ResumeTimer() => IsRunning = true;

    /// <summary>Stops the timer and puts targets back to their pre-start state.</summary>
    public void ResetTimer()
    {
        IsRunning = false;
        Elapsed = 0f;
        ApplyState(0f, forceOffBeforeStart: true);
    }

    // -----------------------------------------------------------------------------

    private void ApplyState(float t, bool forceOffBeforeStart = false)
    {
        foreach (Entry e in entries)
        {
            if (e.target == null) continue;

            bool shouldBeActive = !forceOffBeforeStart
                                  && t >= e.enableAt
                                  && (e.disableAt < 0f || t < e.disableAt);

            if (e.target.activeSelf != shouldBeActive)
                e.target.SetActive(shouldBeActive);
        }
    }

    private float CalculateDuration()
    {
        float max = 0f;
        foreach (Entry e in entries)
            max = Mathf.Max(max, e.enableAt, e.disableAt);
        return max;
    }
}
