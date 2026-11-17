using Mediapipe.Unity;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class ShowWebCam_RandomEvent : RandomEvent
{
    [SerializeField] private RawImage webCamImg;
    [SerializeField] private List<Camera> cams = new List<Camera>();

    [SerializeField] private bool targeted;
    [SerializeField] private int TargetIndex;


    private int CamIndex;
    private Canvas canvas;
    private Texture tex;

    private void Start()
    {
        canvas = GetComponent<Canvas>();

        WebCamDevice[] devices = WebCamTexture.devices;

        tex = LookAwayDetector.Instance.faceMesh.CameraTexture;
        webCamImg.texture = tex;
    }

    public void GetNonMainCameras()
    {
        cams.Clear();
        foreach (Camera cam in Camera.allCameras)
        {
            if (!cam.gameObject.CompareTag("MainCamera"))
                cams.Add(cam);
        }
    }

    private void OnEnable()
    {
        if (tex != null)
        {
            webCamImg.texture = tex;
        }   

        if (canvas == null) canvas = GetComponent<Canvas>();

        GetNonMainCameras();

        if (cams.Count > 0)
        {
            if (targeted)
            {
                CamIndex = TargetIndex;
            }
            else
            {
                CamIndex = Random.Range(0, cams.Count);
            }
               
            canvas.worldCamera = cams[CamIndex];

            AcivateCamFlimmer(cams[CamIndex]);
        }

        if (GameManager.instance != null) GameManager.instance.LookAtCam.AddListener(RemoveEvent);

    }

    private void OnDisable()
    {
        if (cams.Count > 0) AcivateCamFlimmer(cams[CamIndex]);

        if (GameManager.instance != null) GameManager.instance.LookAtCam.RemoveListener(RemoveEvent);
    }

}
