using System.Collections;
using UnityEngine;

public class BigEye_RandomEvent : RandomEvent
{
    [SerializeField] private GameObject eyeImg;    
    [SerializeField] private float eyeDelay;

    void OnEnable()
    {
        eyeImg.SetActive(false);
        ActivateAllCamsFlimmer();
        StartCoroutine(EnableEyeAfterDelay());
        GameManager.instance.LookAtCam.AddListener(RemoveEvent);
    }

    private void OnDisable()
    {
        ActivateAllCamsFlimmer();
        GameManager.instance.LookAtCam.RemoveListener(RemoveEvent);
    }

    IEnumerator EnableEyeAfterDelay()
    {
        yield return new WaitForSeconds(eyeDelay);
        eyeImg.SetActive(true);

    }


}
