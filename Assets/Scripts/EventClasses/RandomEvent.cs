using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

public class RandomEvent : MonoBehaviour
{
    [SerializeField] private bool isPermanent;
    [SerializeField] private float eventDuration;

    [Tooltip("Leave empty to track all enabled cameras in the scene.")]
    [SerializeField] private Camera[] camerasToTrack;

    [Tooltip("Renderer whose bounds are used. Auto-filled if empty.")]
    [SerializeField] private Renderer targetRenderer;

    [Tooltip("Layers that can block line of sight. Exclude the camera/player layers if they get in the way.")]
    [SerializeField] private LayerMask occluderMask = ~0;

    private readonly Dictionary<Camera, bool> visibility = new Dictionary<Camera, bool>();
    private readonly List<Camera> scratch = new List<Camera>();
    private readonly Plane[] planes = new Plane[6];
    private readonly Vector3[] samplePoints = new Vector3[9];
    [SerializeField] private bool sampleBoundsCorners = true;

    private void Awake()
    {
        if (targetRenderer == null)
            targetRenderer = GetComponentInChildren<Renderer>();
    }


    private void RefreshVisibility()
    {
        var cams = (camerasToTrack != null && camerasToTrack.Length > 0)
            ? camerasToTrack
            : Camera.allCameras;

        foreach (var cam in cams)
        {
            if (cam == null) continue;

            bool nowVisible = cam.enabled && IsVisibleTo(cam);
            visibility.TryGetValue(cam, out bool wasVisible);

            if (nowVisible && !wasVisible)
            {
                visibility[cam] = true;
                AcivateCamFlimmer(cam);
            }
            else if (!nowVisible && wasVisible)
            {
                visibility[cam] = false;
                AcivateCamFlimmer(cam);
            }
        }
    } 

    private void ReCheckCams()
    {
        var cams = (camerasToTrack != null && camerasToTrack.Length > 0)
    ? camerasToTrack
    : Camera.allCameras;

        foreach (var cam in cams)
        {
            if (cam == null) continue;

            bool nowVisible = cam.enabled && IsVisibleTo(cam);
            visibility.TryGetValue(cam, out bool wasVisible);

            if (nowVisible && !wasVisible)
            {
                visibility[cam] = true;
                
            }
            else if (!nowVisible && wasVisible)
            {
                visibility[cam] = false;
                
            }
        }
    }



    private bool IsVisibleTo(Camera cam)
    {
        if (targetRenderer == null) return false;

        // 1. Does this camera even render our layer?
        if ((cam.cullingMask & (1 << gameObject.layer)) == 0) return false;

        // 2. Cheap frustum rejection
        Bounds b = targetRenderer.bounds;
        GeometryUtility.CalculateFrustumPlanes(cam, planes);
        if (!GeometryUtility.TestPlanesAABB(planes, b)) return false;

        // 3. Line-of-sight: any sample point that is on screen and unblocked counts
        int count = FillSamplePoints(b);
        for (int i = 0; i < count; i++)
        {
            if (PointVisible(cam, samplePoints[i]))
                return true;
        }
        return false;
    }

    private int FillSamplePoints(Bounds b)
    {
        samplePoints[0] = b.center;
        if (!sampleBoundsCorners) return 1;

        Vector3 c = b.center, e = b.extents;
        int i = 1;
        for (int x = -1; x <= 1; x += 2)
            for (int y = -1; y <= 1; y += 2)
                for (int z = -1; z <= 1; z += 2)
                    samplePoints[i++] = c + new Vector3(e.x * x, e.y * y, e.z * z);
        return 9;
    }

    private bool PointVisible(Camera cam, Vector3 point)
    {
        Vector3 vp = cam.WorldToViewportPoint(point);
        if (vp.z <= cam.nearClipPlane || vp.z >= cam.farClipPlane) return false;
        if (vp.x < 0f || vp.x > 1f || vp.y < 0f || vp.y > 1f) return false;

        Vector3 camPos = cam.transform.position;
        Vector3 origin = camPos;

        Vector3 toPoint = point - origin;
        float dist = toPoint.magnitude;
        if (dist < 0.0001f) return true;

        if (Physics.Raycast(origin, toPoint / dist, out RaycastHit hit, dist, occluderMask, QueryTriggerInteraction.Ignore))
        {
            // Hitting our own collider means nothing is in the way
            return hit.transform == transform || hit.transform.IsChildOf(transform);
        }

        // Nothing hit between camera and point
        return true;
    }


    protected void AcivateCamFlimmer(Camera cam)
    {
        Debug.Log($"{name} entered view of {cam.name}");
        if (cam.gameObject.GetComponent<CamFlimmer>() != null)
        {
            cam.gameObject.GetComponent<CamFlimmer>().StartFlimmer();
        }

    }


    protected void ActivateAllCamsFlimmer()
    {
        var cams = Camera.allCameras;

        foreach (var cam in cams)
        {
            if (cam.gameObject.gameObject.GetComponent<CamFlimmer>() != null) 
            {
                cam.gameObject.gameObject.GetComponent<CamFlimmer>().StartFlimmer();
            }
            

        }
    }

    private void OnEnable() 
    {
        RefreshVisibility();

        if (GameManager.instance != null)
        {
            GameManager.instance.LookAtCam.AddListener(RemoveEvent);
            GameManager.instance.LookAtTerminal.AddListener(StartEvent);
        }
    }
    private void OnDisable() 
    {
        ReCheckCams();

        scratch.Clear();
        foreach (var kvp in visibility)
            if (kvp.Value) scratch.Add(kvp.Key);

        visibility.Clear();

        foreach (var cam in scratch)
            if (cam != null) AcivateCamFlimmer(cam);

        if(GameManager.instance != null)
        {
            GameManager.instance.LookAtCam.RemoveListener(RemoveEvent);
            GameManager.instance.LookAtTerminal.RemoveListener(StartEvent);
        }

    } 

    private void StartEvent()
    {

    }

    protected void RemoveEvent()
    {
        if (!isPermanent)
        {
            StartCoroutine(DisappearAfterTime());
        }
    }

    protected IEnumerator DisappearAfterTime()
    {
        Debug.Log("Event is now Closing");
        yield return new WaitForSeconds(eventDuration);
        gameObject.SetActive(false);
    }


}
