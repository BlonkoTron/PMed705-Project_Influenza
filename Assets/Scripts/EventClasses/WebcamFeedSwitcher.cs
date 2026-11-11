using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Swaps surveillance camera feeds for the live webcam, so the player sees themselves on the cams.
// Works like VideoFeedSwitcher: each camera gets an overlay covering exactly its part of the screen.
//
// The webcam image comes from the face tracker (MediaPipe already has the webcam open, and most
// webcams can't be opened twice). If there's no face tracker in the scene, it opens the webcam itself.
//
// Public functions for Unity's event system (UnityEvents):
//   ShowWebcam()  - switch the feeds to the webcam
//   ShowCameras() - switch back to the live camera feeds
//   ToggleWebcam()
//   SetWebcamVisible(bool)
public class WebcamFeedSwitcher : MonoBehaviour
{
    public enum Trigger
    {
        None,                   // only the public functions / test key switch it
        WhenLookingAtCams,      // you look back at the surveillance screen (GameManager.LookAtCam)
        WhenLookingAtTerminal,  // you look back at the webcam/terminal screen (GameManager.LookAtTerminal)
    }

    public enum Coverage
    {
        AllCameras,             // every feed shows the webcam
        RandomCameras,          // only a few random feeds (see Random Camera Count)
    }

    [Header("Feeds")]
    [Tooltip("Cameras whose feed can be replaced. Leave empty to use every camera except the MainCamera.")]
    [SerializeField] private Camera[] feedCameras;
    [SerializeField] private Coverage showOn = Coverage.AllCameras;
    [Tooltip("How many random feeds show the webcam (when Show On = Random Cameras). New picks each time.")]
    [Min(1)] [SerializeField] private int randomCameraCount = 1;

    [Header("Look")]
    [Tooltip("Mirror the image left/right, like a selfie camera.")]
    [SerializeField] private bool mirror = false;
    [Tooltip("Flip the image upside down (some webcams come in upside down).")]
    [SerializeField] private bool flipVertical = false;
    [Tooltip("Tint over the webcam image. White = no change. Try a pale green or grey for a CCTV look.")]
    [SerializeField] private Color tint = Color.white;

    [Header("Webcam Fallback (no face tracker)")]
    [Tooltip("If the face tracker isn't running, open the webcam directly.")]
    [SerializeField] private bool openWebcamIfNoTracker = true;
    [Tooltip("Webcam name to open. Empty = the first webcam found.")]
    [SerializeField] private string webcamName = "";

    [Header("Temporary Trigger (until the event system is set up)")]
    [Tooltip("Which look direction switches to the webcam. Set to None once you call ShowWebcam() from your own events.")]
    [SerializeField] private Trigger showWebcamWhen = Trigger.WhenLookingAtCams;
    [Tooltip("Switch back to the live feeds when you look at the other screen.")]
    [SerializeField] private bool switchBackOnOtherScreen = true;
    [Tooltip("Play the camera static/flimmer effect when switching (needs CamFlimmer on the camera).")]
    [SerializeField] private bool flimmerOnSwitch = true;

    [Header("Testing")]
    [Tooltip("Press this key in play mode to toggle the webcam on and off. None = off.")]
    [SerializeField] private KeyCode testToggleKey = KeyCode.B;

    public bool WebcamVisible { get; private set; }

    private class Feed
    {
        public Camera camera;
        public Canvas canvas;
        public RawImage image;
        public bool showing;
    }

    private readonly List<Feed> feeds = new List<Feed>();
    private WebCamTexture ownWebcam;
    private bool listening;
    private bool warnedNoTexture;

    private void Start()
    {
        BuildFeeds();
        Listen(true);
    }

    private void OnEnable()
    {
        if (feeds.Count > 0) Listen(true);   // Start handles the very first time
    }

    private void OnDisable()
    {
        Listen(false);
        ShowCameras();
    }

    private void OnDestroy()
    {
        foreach (var f in feeds)
            if (f.canvas != null) Destroy(f.canvas.gameObject);
        feeds.Clear();
        StopOwnWebcam();
    }

    private void Update()
    {
        if (testToggleKey != KeyCode.None && Input.GetKeyDown(testToggleKey))
            ToggleWebcam();
    }

    // The face tracker's texture is only valid for the current frame, so re-fetch it every frame.
    private void LateUpdate()
    {
        if (!WebcamVisible) return;

        Texture tex = GetWebcamTexture();
        if (tex == null && !warnedNoTexture)
        {
            warnedNoTexture = true;
            Debug.LogWarning("WebcamFeedSwitcher: no webcam image yet (face tracker not running and no webcam found?).", this);
        }

        foreach (var f in feeds)
        {
            if (!f.showing) continue;
            f.image.texture = tex;
            f.image.color = tex != null ? tint : Color.black;   // black until the webcam is ready
        }
    }

    // ---------- Public functions (for UnityEvents) ----------

    public void ShowWebcam() => SetWebcamVisible(true);
    public void ShowCameras() => SetWebcamVisible(false);
    public void ToggleWebcam() => SetWebcamVisible(!WebcamVisible);

    public void SetWebcamVisible(bool visible)
    {
        if (visible == WebcamVisible || feeds.Count == 0) return;
        WebcamVisible = visible;
        warnedNoTexture = false;

        // Choose which feeds show the webcam this time.
        var picks = new HashSet<Feed>();
        if (visible)
        {
            if (showOn == Coverage.AllCameras) picks.UnionWith(feeds);
            else
            {
                var shuffled = new List<Feed>(feeds);
                for (int i = shuffled.Count - 1; i > 0; i--)
                {
                    int j = Random.Range(0, i + 1);
                    (shuffled[i], shuffled[j]) = (shuffled[j], shuffled[i]);
                }
                for (int i = 0; i < Mathf.Min(randomCameraCount, shuffled.Count); i++) picks.Add(shuffled[i]);
            }
        }

        foreach (var f in feeds)
        {
            bool show = picks.Contains(f);
            if (show == f.showing) continue;
            f.showing = show;
            f.canvas.enabled = show;
            f.image.uvRect = new Rect(mirror ? 1f : 0f, flipVertical ? 1f : 0f, mirror ? -1f : 1f, flipVertical ? -1f : 1f);

            if (flimmerOnSwitch && f.camera != null)
            {
                var flimmer = f.camera.GetComponent<CamFlimmer>();
                if (flimmer != null && flimmer.isActiveAndEnabled) flimmer.StartFlimmer();
            }
        }

        if (!visible) StopOwnWebcam();
        LateUpdate();   // show the image straight away instead of next frame

        Debug.Log(visible ? $"WebcamFeedSwitcher: showing webcam on {picks.Count} feed(s)" : "WebcamFeedSwitcher: showing live cameras");
    }

    // ---------- Webcam image ----------

    private Texture GetWebcamTexture()
    {
        var detector = LookAwayDetector.Instance;
        if (detector != null && detector.faceMesh != null && detector.faceMesh.isActiveAndEnabled)
        {
            Texture tex = detector.faceMesh.CameraTexture;
            if (tex != null) return tex;
            return null;   // tracker exists but isn't ready yet: don't fight it for the webcam
        }

        if (!openWebcamIfNoTracker) return null;

        if (ownWebcam == null)
        {
            if (WebCamTexture.devices.Length == 0) return null;
            ownWebcam = string.IsNullOrEmpty(webcamName) ? new WebCamTexture() : new WebCamTexture(webcamName);
        }
        if (!ownWebcam.isPlaying) ownWebcam.Play();
        return ownWebcam;
    }

    private void StopOwnWebcam()
    {
        if (ownWebcam == null) return;
        if (ownWebcam.isPlaying) ownWebcam.Stop();
        Destroy(ownWebcam);
        ownWebcam = null;
    }

    // ---------- Temporary face tracker hookup ----------

    private void Listen(bool on)
    {
        if (GameManager.instance == null || on == listening) return;
        listening = on;

        if (on)
        {
            GameManager.instance.LookAtCam.AddListener(OnLookAtCams);
            GameManager.instance.LookAtTerminal.AddListener(OnLookAtTerminal);
        }
        else
        {
            GameManager.instance.LookAtCam.RemoveListener(OnLookAtCams);
            GameManager.instance.LookAtTerminal.RemoveListener(OnLookAtTerminal);
        }
    }

    private void OnLookAtCams()
    {
        if (showWebcamWhen == Trigger.WhenLookingAtCams) ShowWebcam();
        else if (showWebcamWhen == Trigger.WhenLookingAtTerminal && switchBackOnOtherScreen) ShowCameras();
    }

    private void OnLookAtTerminal()
    {
        if (showWebcamWhen == Trigger.WhenLookingAtTerminal) ShowWebcam();
        else if (showWebcamWhen == Trigger.WhenLookingAtCams && switchBackOnOtherScreen) ShowCameras();
    }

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
            cams.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
        }

        foreach (var cam in cams)
        {
            // Overlay canvas drawn by this camera only, so it covers exactly its part of the screen.
            var go = new GameObject($"WebcamFeed ({cam.name})", typeof(RectTransform), typeof(Canvas), typeof(RawImage));
            go.transform.SetParent(transform, false);
            go.layer = PickVisibleLayer(cam);

            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = cam.nearClipPlane + 0.02f;
            canvas.sortingOrder = -1;   // static/flimmer canvases (order 0+) still draw on top
            canvas.enabled = false;

            var image = go.GetComponent<RawImage>();
            image.raycastTarget = false;
            image.color = Color.black;

            feeds.Add(new Feed { camera = cam, canvas = canvas, image = image });
        }
    }

    // The overlay has to be on a layer the camera draws. Prefer the UI layer.
    private int PickVisibleLayer(Camera cam)
    {
        int ui = LayerMask.NameToLayer("UI");
        if (ui >= 0 && (cam.cullingMask & (1 << ui)) != 0) return ui;
        for (int i = 0; i < 32; i++)
            if ((cam.cullingMask & (1 << i)) != 0) return i;
        Debug.LogWarning($"WebcamFeedSwitcher: {cam.name} draws no layers, so the webcam can't show on it.", cam);
        return 0;
    }
}
