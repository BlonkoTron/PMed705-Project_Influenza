using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

// Swaps the surveillance camera feeds for pre-recorded videos (mp4).
// For every camera it builds an overlay (Screen Space - Camera canvas + RawImage) that covers
// exactly that camera's part of the screen, and plays a video on it.
//
// Public functions for Unity's event system (UnityEvents):
//   ShowVideos()  - switch the feeds to the videos (starts playing)
//   ShowCameras() - switch back to the live camera feeds
//   ToggleVideos()
//   SetVideosVisible(bool)
//
// Until that's hooked up, "Temporary Trigger" connects it to the face tracker for you,
// and the test key switches it by hand.
public class VideoFeedSwitcher : MonoBehaviour
{
    public enum Trigger
    {
        None,                   // only the public functions / test key switch it
        WhenLookingAtCams,      // you look back at the surveillance screen (GameManager.LookAtCam)
        WhenLookingAtTerminal,  // you look back at the webcam/terminal screen (GameManager.LookAtTerminal)
    }

    [Header("Feeds")]
    [Tooltip("Cameras whose feed gets replaced. Leave empty to use every camera except the MainCamera.")]
    [SerializeField] private Camera[] feedCameras;
    [Tooltip("Videos to play. Camera 1 gets video 1, camera 2 gets video 2, and so on (repeats if there are fewer videos than cameras).")]
    [SerializeField] private VideoClip[] videos;
    [Tooltip("Pick the videos at random instead of in order.")]
    [SerializeField] private bool randomOrder = false;

    [Header("Playback")]
    [SerializeField] private bool loopVideos = true;
    [Tooltip("Start each video from the beginning every time it's shown. Off = carries on where it paused.")]
    [SerializeField] private bool restartOnShow = true;
    [SerializeField] private bool muteAudio = true;
    [Tooltip("Size of the video texture when a camera has no video (black screen).")]
    [SerializeField] private Vector2Int fallbackResolution = new Vector2Int(1280, 720);

    [Header("Temporary Trigger (until the event system is set up)")]
    [Tooltip("Which look direction switches to the videos. Set to None once you call ShowVideos() from your own events.")]
    [SerializeField] private Trigger showVideosWhen = Trigger.WhenLookingAtCams;
    [Tooltip("Switch back to the live feeds when you look at the other screen.")]
    [SerializeField] private bool switchBackOnOtherScreen = true;
    [Tooltip("Play the camera static/flimmer effect when switching (needs CamFlimmer on the camera).")]
    [SerializeField] private bool flimmerOnSwitch = true;

    [Header("Testing")]
    [Tooltip("Press this key in play mode to toggle the videos on and off. None = off.")]
    [SerializeField] private KeyCode testToggleKey = KeyCode.V;

    public bool VideosVisible { get; private set; }

    private class Feed
    {
        public Camera camera;
        public GameObject overlay;
        public VideoPlayer player;
        public RenderTexture texture;
    }

    private readonly List<Feed> feeds = new List<Feed>();
    private bool listening;

    private void Start()
    {
        BuildFeeds();
        SetOverlaysActive(false);
        //Listen(true);

        if (GameManager.instance != null) { GameManager.instance.ChangeToVideo.AddListener(ShowVideos); }

    }

    private void OnEnable()
    {
        //if (feeds.Count > 0) Listen(true);   // Start handles the very first time

        if (GameManager.instance != null) { GameManager.instance.ChangeToVideo.AddListener(ShowVideos); }

    }

    private void OnDisable()
    {
        //Listen(false);
        ShowCameras();

        if (GameManager.instance != null) { GameManager.instance.ChangeToVideo.RemoveListener(ShowVideos); }

    }

    private void OnDestroy()
    {
        foreach (var f in feeds)
        {
            if (f.overlay != null) Destroy(f.overlay);
            if (f.texture != null) { f.texture.Release(); Destroy(f.texture); }
        }
        feeds.Clear();
    }

    // ---------- Public functions (for UnityEvents) ----------

    public void ShowVideos() => SetVideosVisible(true);
    public void ShowCameras() => SetVideosVisible(false);
    public void ToggleVideos() => SetVideosVisible(!VideosVisible);

    public void SetVideosVisible(bool visible)
    {
        if (visible == VideosVisible || feeds.Count == 0) return;
        VideosVisible = visible;

        SetOverlaysActive(visible);

        foreach (var f in feeds)
        {
            if (f.camera == null || f.player == null || f.player.clip == null) continue;
            if (visible)
            {
                if (restartOnShow) f.player.time = 0;
                f.player.Play();
            }
            else
            {
                f.player.Pause();
            }

            if (flimmerOnSwitch)
            {
                var flimmer = f.camera.GetComponent<CamFlimmer>();
                if (flimmer != null && flimmer.isActiveAndEnabled) flimmer.StartFlimmer();
            }
        }

        Debug.Log(visible ? "VideoFeedSwitcher: showing videos" : "VideoFeedSwitcher: showing live cameras");
    }

    // ---------- Temporary face tracker hookup ----------
    /*
    private void Listen(bool on)
    {
        if (GameManager.instance == null || on == listening) return;
        listening = on;

        var cams = GameManager.instance.LookAtCam;
        var terminal = GameManager.instance.LookAtTerminal;

        if (on)
        {
            cams.AddListener(OnLookAtCams);
            terminal.AddListener(OnLookAtTerminal);
        }
        else
        {
            cams.RemoveListener(OnLookAtCams);
            terminal.RemoveListener(OnLookAtTerminal);
        }
    }

    private void OnLookAtCams()
    {
        if (showVideosWhen == Trigger.WhenLookingAtCams) ShowVideos();
        else if (showVideosWhen == Trigger.WhenLookingAtTerminal && switchBackOnOtherScreen) ShowCameras();
    }

    private void OnLookAtTerminal()
    {
        if (showVideosWhen == Trigger.WhenLookingAtTerminal) ShowVideos();
        else if (showVideosWhen == Trigger.WhenLookingAtCams && switchBackOnOtherScreen) ShowCameras();
    }
    */
    // ---------- Building the overlays ----------

    private void BuildFeeds()
    {
        var cams = new List<Camera>();
        if (feedCameras != null && feedCameras.Length > 0)
        {
            foreach (var c in feedCameras) if (c != null) cams.Add(c);
        }
        else
        {
            foreach (var c in Camera.allCameras)
                if (!c.CompareTag("MainCamera")) cams.Add(c);
            cams.Sort((a, b) => string.CompareOrdinal(a.name, b.name));   // Cam1, Cam2, ... in order
        }

        if (videos == null || videos.Length == 0)
            Debug.LogWarning("VideoFeedSwitcher: no videos assigned, the feeds will turn black.", this);

        var order = new List<VideoClip>();
        if (videos != null) order.AddRange(videos);
        if (randomOrder)
        {
            for (int i = order.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (order[i], order[j]) = (order[j], order[i]);
            }
        }

        for (int i = 0; i < cams.Count; i++)
        {
            VideoClip clip = order.Count > 0 ? order[i % order.Count] : null;
            feeds.Add(BuildFeed(cams[i], clip));
        }
    }

    private Feed BuildFeed(Camera cam, VideoClip clip)
    {
        var feed = new Feed { camera = cam };

        int w = clip != null && clip.width > 0 ? (int)clip.width : fallbackResolution.x;
        int h = clip != null && clip.height > 0 ? (int)clip.height : fallbackResolution.y;
        feed.texture = new RenderTexture(w, h, 0) { name = $"VideoFeed_{cam.name}" };
        feed.texture.Create();
        ClearToBlack(feed.texture);

        // Overlay canvas drawn by this camera only, so it covers exactly its part of the screen.
        var overlay = new GameObject($"VideoFeed ({cam.name})", typeof(RectTransform), typeof(Canvas), typeof(RawImage));
        overlay.transform.SetParent(transform, false);
        overlay.layer = PickVisibleLayer(cam);

        var canvas = overlay.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = cam;
        canvas.planeDistance = cam.nearClipPlane + 0.02f;
        canvas.sortingOrder = -1;   // static/flimmer canvases (order 0+) still draw on top

        var image = overlay.GetComponent<RawImage>();
        image.texture = feed.texture;
        image.raycastTarget = false;
        // A Canvas root fills its camera's view automatically, so the RawImage covers the whole feed.

        var player = overlay.AddComponent<VideoPlayer>();
        player.playOnAwake = false;
        player.isLooping = loopVideos;
        player.renderMode = VideoRenderMode.RenderTexture;
        player.targetTexture = feed.texture;
        player.audioOutputMode = muteAudio ? VideoAudioOutputMode.None : VideoAudioOutputMode.Direct;
        player.clip = clip;
        if (clip != null) player.Prepare();   // load now so switching is instant

        feed.overlay = overlay;
        feed.player = player;
        return feed;
    }

    private void SetOverlaysActive(bool active)
    {
        foreach (var f in feeds)
            if (f.overlay != null) f.overlay.GetComponent<Canvas>().enabled = active;
    }

    // The overlay has to be on a layer the camera draws. Prefer the UI layer.
    private int PickVisibleLayer(Camera cam)
    {
        int ui = LayerMask.NameToLayer("UI");
        if (ui >= 0 && (cam.cullingMask & (1 << ui)) != 0) return ui;
        for (int i = 0; i < 32; i++)
            if ((cam.cullingMask & (1 << i)) != 0) return i;
        Debug.LogWarning($"VideoFeedSwitcher: {cam.name} draws no layers, so the video can't show on it.", cam);
        return 0;
    }

    private static void ClearToBlack(RenderTexture rt)
    {
        var previous = RenderTexture.active;
        RenderTexture.active = rt;
        GL.Clear(true, true, Color.black);
        RenderTexture.active = previous;
    }
}
