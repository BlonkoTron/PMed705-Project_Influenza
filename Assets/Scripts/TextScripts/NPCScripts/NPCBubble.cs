using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

// A text bubble that floats above an NPC's head and faces whichever camera is drawing it.
// With several cameras on screen, it turns to face each one right before that camera renders,
// so every camera sees it straight on.
// Create one with NPCBubble.Create(...) and remove it with Destroy(bubble.gameObject).
public class NPCBubble : MonoBehaviour
{
    static readonly List<NPCBubble> active = new List<NPCBubble>();
    static bool hooked;

    Transform target;
    Renderer[] targetRenderers;
    float heightOffset;
    Camera[] faceCameras;   // empty/null = face every camera

    // prefab: optional. Any prefab with a TMP_Text somewhere inside (e.g. a world-space Canvas).
    // If null, a simple dark box with white text is built in code.
    // cameras: the cameras the bubble should face. Null or empty = all cameras.
    public static NPCBubble Create(Transform target, string text, GameObject prefab, Camera[] cameras = null,
                                   float heightOffset = 0.15f, float scale = 0.003f)
    {
        GameObject go = prefab != null ? Instantiate(prefab) : BuildDefault(scale);
        go.name = $"Bubble ({target.name})";

        var label = go.GetComponentInChildren<TMP_Text>(true);
        if (label != null) label.text = text;
        else Debug.LogWarning("NPCBubble: the bubble prefab has no TMP_Text in it.", go);

        if (prefab == null) FitDefaultBackground(go, label);
        else if (go.GetComponentInChildren<Canvas>(true) != null)
            Debug.LogWarning("NPCBubble: the bubble prefab uses a Canvas. Canvases can't turn separately for each camera, " +
                             "so with several cameras some will see it at an angle. Use a 3D TextMeshPro (not UI) + a SpriteRenderer instead.", go);

        var bubble = go.AddComponent<NPCBubble>();
        bubble.target = target;
        bubble.targetRenderers = target.GetComponentsInChildren<Renderer>();
        bubble.heightOffset = heightOffset;
        bubble.faceCameras = cameras;
        bubble.LateUpdate();
        return bubble;
    }

    void OnEnable()
    {
        active.Add(this);
        if (!hooked)
        {
            RenderPipelineManager.beginCameraRendering += OnBeginCameraRendering; // URP / HDRP
            Camera.onPreCull += FaceCamera;                                       // built-in pipeline
            hooked = true;
        }
    }

    void OnDisable()
    {
        active.Remove(this);
        if (active.Count == 0 && hooked)
        {
            RenderPipelineManager.beginCameraRendering -= OnBeginCameraRendering;
            Camera.onPreCull -= FaceCamera;
            hooked = false;
        }
    }

    static void OnBeginCameraRendering(ScriptableRenderContext context, Camera cam) => FaceCamera(cam);

    // Runs right before each camera draws: turn every bubble to face that camera.
    static void FaceCamera(Camera cam)
    {
        if (cam == null) return;
        Quaternion rot = cam.transform.rotation;
        foreach (var b in active)
        {
            if (b == null) continue;
            if (b.faceCameras != null && b.faceCameras.Length > 0 &&
                System.Array.IndexOf(b.faceCameras, cam) < 0 &&
                cam.cameraType != CameraType.SceneView)
                continue;
            b.transform.rotation = rot;
        }
    }

    void LateUpdate()
    {
        if (target == null) { Destroy(gameObject); return; }

        // Sit just above the top of the NPC's mesh (follows animations, sitting etc.).
        float top = target.position.y + 1.8f * target.lossyScale.y;
        bool found = false;
        foreach (var r in targetRenderers)
        {
            if (r == null || !r.enabled || !r.gameObject.activeInHierarchy) continue;
            if (r is ParticleSystemRenderer) continue;
            top = found ? Mathf.Max(top, r.bounds.max.y) : r.bounds.max.y;
            found = true;
        }
        transform.position = new Vector3(target.position.x, top + heightOffset, target.position.z);
    }

    // The default bubble: a 3D TextMeshPro text (not UI) in front of a dark sprite box.
    // Plain 3D renderers can be re-rotated for every camera; UI canvases can't.
    static Sprite boxSprite;
    const float BoxPadX = 0.12f, BoxPadY = 0.06f;

    static GameObject BuildDefault(float scale)
    {
        var root = new GameObject("Bubble");
        root.transform.localScale = Vector3.one * (scale / 0.003f);   // 0.003 = the original default size

        if (boxSprite == null)
        {
            var tex = Texture2D.whiteTexture;
            boxSprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), tex.width);
        }
        var bg = new GameObject("Background", typeof(SpriteRenderer));
        bg.transform.SetParent(root.transform, false);
        var sr = bg.GetComponent<SpriteRenderer>();
        sr.sprite = boxSprite;
        sr.color = new Color(0f, 0f, 0f, 0.75f);
        sr.sortingOrder = 0;

        var textGo = new GameObject("Text", typeof(TextMeshPro));
        textGo.transform.SetParent(root.transform, false);
        textGo.transform.localPosition = new Vector3(0f, 0f, -0.01f);   // just in front of the box
        var tmp = textGo.GetComponent<TextMeshPro>();
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;
        tmp.fontSize = 1.5f;
        tmp.enableAutoSizing = false;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.GetComponent<MeshRenderer>().sortingOrder = 1;               // drawn on top of the box

        return root;
    }

    // Sizes the default box to fit the text.
    static void FitDefaultBackground(GameObject root, TMP_Text label)
    {
        if (label == null) return;
        Vector2 size = label.GetPreferredValues(label.text);
        label.rectTransform.sizeDelta = size;
        var bg = root.transform.Find("Background");
        if (bg != null) bg.localScale = new Vector3(size.x + BoxPadX * 2f, size.y + BoxPadY * 2f, 1f);
    }
}
