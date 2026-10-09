using TMPro;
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

    bool lookEventCalled = false;
    float lookAwayTime;
    float lookAwayEventThreshold = 3f;

    float lookAtTime;
    float lookAtEventThreshold = 3f;

    private int blinkCount;

    void Awake()
    {
        _tracker = GetComponent<ScreenGazeTracker>();
        _audio = GetComponent<AudioSource>();
        _audio.playOnAwake = false;
    }

    private void FixedUpdate()
    {
        if(_lookedAway)
        {
            if (lookAwayTime >= lookAwayEventThreshold)
            {
                if (!lookEventCalled)
                {
                    lookEventCalled = true;
                    Debug.Log("DO THE THING");
                    lookAwayTime = 0f;
                }
                
            }
            else
            {
                lookAwayTime += Time.fixedDeltaTime;
            }
        }
        else if (!_lookedAway)
        {
            if (lookAtTime >= lookAtEventThreshold)
            {
                if (!lookEventCalled) 
                {
                    lookEventCalled = true;
                    Debug.Log("DO THE THING ALSO");
                    lookAtTime = 0;

                }
            }
            else
            {
                lookAtTime += Time.fixedDeltaTime;
            }
        }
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

        blinkCount++;
        Debug.Log("Blinks: " + blinkCount);

    }

    void Play(AudioClip clip, string message)
    {
        _audio.PlayOneShot(clip, volume);
        if (logEvents) Debug.Log($"[Gaze] {message}");
    }

}
