using UnityEngine;

/// <summary>
/// Plays a sound when the player looks away, a shorter sound when they blink,
/// and another sound when they look back after having looked away.
///
/// Setup: put the UnitEye prefab in the scene, add this component to an empty GameObject
/// and press Play. A ScreenGazeTracker and AudioSource are added automatically.
/// Assign your own clips in the Inspector, or leave them empty to use generated beeps.
/// </summary>
[RequireComponent(typeof(ScreenGazeTracker))]
[RequireComponent(typeof(AudioSource))]
public class GazeSoundFeedback : MonoBehaviour
{
    [Header("Sounds (leave empty for generated beeps)")]
    public AudioClip lookAwaySound;
    public AudioClip blinkSound;
    public AudioClip lookBackSound;

    [Range(0f, 1f)] public float volume = 0.8f;

    [Header("Behaviour")]
    [Tooltip("Off: 'look away' means not looking at any screen. On: moving from one screen to another also counts.")]
    public bool screenSwitchCountsAsLookAway = false;

    [Tooltip("Write each event to the Console.")]
    public bool logEvents = true;

    ScreenGazeTracker _tracker;
    AudioSource _audio;
    bool _lookedAway;

    void Awake()
    {
        _tracker = GetComponent<ScreenGazeTracker>();
        _audio = GetComponent<AudioSource>();
        _audio.playOnAwake = false;

        if (lookAwaySound == null) lookAwaySound = CreateTone("LookAway", 330f, 0.5f);
        if (blinkSound == null) blinkSound = CreateTone("Blink", 1200f, 0.06f);
        if (lookBackSound == null) lookBackSound = CreateTone("LookBack", 660f, 0.3f, 880f);
    }

    void OnEnable()
    {
        _tracker.onScreenChanged.AddListener(OnScreenChanged);
        _tracker.onBlink.AddListener(OnBlink);
    }

    void OnDisable()
    {
        _tracker.onScreenChanged.RemoveListener(OnScreenChanged);
        _tracker.onBlink.RemoveListener(OnBlink);
    }

    void OnScreenChanged(string from, string to)
    {
        bool lookingAtNothing = string.IsNullOrEmpty(to);
        bool switchedScreens = !string.IsNullOrEmpty(from) && !lookingAtNothing;

        if (lookingAtNothing || (screenSwitchCountsAsLookAway && switchedScreens))
        {
            Play(lookAwaySound, $"Looked away from '{from}'");
            _lookedAway = true;
        }

        // A screen switch is both a look away and a look back
        if (!lookingAtNothing && _lookedAway)
        {
            Play(lookBackSound, $"Looked back at '{to}'");
            _lookedAway = false;
        }
    }

    void OnBlink(float duration)
    {
        Play(blinkSound, $"Blink ({duration:0.00}s)");
    }

    void Play(AudioClip clip, string message)
    {
        _audio.PlayOneShot(clip, volume);
        if (logEvents) Debug.Log($"[Gaze] {message}");
    }

    /// <summary>
    /// Builds a sine beep, optionally sliding to endFrequency, with short fades to avoid clicks.
    /// </summary>
    static AudioClip CreateTone(string name, float frequency, float duration, float endFrequency = -1f)
    {
        const int sampleRate = 44100;
        if (endFrequency < 0f) endFrequency = frequency;

        int sampleCount = Mathf.CeilToInt(sampleRate * duration);
        int fadeSamples = Mathf.Min(sampleCount / 4, sampleRate / 100);
        var data = new float[sampleCount];
        float phase = 0f;

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleCount;
            phase += 2f * Mathf.PI * Mathf.Lerp(frequency, endFrequency, t) / sampleRate;

            float envelope = 1f;
            if (i < fadeSamples) envelope = (float)i / fadeSamples;
            else if (i > sampleCount - fadeSamples) envelope = (float)(sampleCount - i) / fadeSamples;

            data[i] = Mathf.Sin(phase) * envelope * 0.5f;
        }

        var clip = AudioClip.Create(name, sampleCount, 1, sampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
