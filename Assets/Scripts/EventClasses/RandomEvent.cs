using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

public class RandomEvent : MonoBehaviour
{

    [SerializeField] private float eventDuration;

    [Tooltip("Leave empty to track all enabled cameras in the scene.")]
    [SerializeField] private Camera[] camerasToTrack;

    [Tooltip("Renderer whose bounds are used. Auto-filled if empty.")]
    [SerializeField] private Renderer targetRenderer;

    private readonly List<Camera> scratch = new List<Camera>();
    private readonly Dictionary<Camera, bool> visibility = new Dictionary<Camera, bool>();
    private readonly Plane[] planes = new Plane[6];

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
        GeometryUtility.CalculateFrustumPlanes(cam, planes);
        return GeometryUtility.TestPlanesAABB(planes, targetRenderer.bounds);
    }

    private void AcivateCamFlimmer(Camera cam)
    {
        Debug.Log($"{name} entered view of {cam.name}");
        if (cam.gameObject.GetComponent<CamFlimmer>() != null)
        {
            cam.gameObject.GetComponent<CamFlimmer>().StartFlimmer();
        }

    }


    private void OnEnable() 
    {
        RefreshVisibility();

        GameManager.instance.LookAtCam.AddListener(RemoveEvent); 
        GameManager.instance.LookAtTerminal.AddListener(StartEvent);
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

        GameManager.instance.LookAtCam.RemoveListener(RemoveEvent);
        GameManager.instance.LookAtTerminal.RemoveListener(StartEvent);
    } 

    private void StartEvent()
    {

    }

    private void RemoveEvent()
    {
        StartCoroutine(DisappearAfterTime());
    }
    
    private IEnumerator DisappearAfterTime()
    {
        Debug.Log("Event is now Closing");
        yield return new WaitForSeconds(eventDuration);
        gameObject.SetActive(false);
    }


}
