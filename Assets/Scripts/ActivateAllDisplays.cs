using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;

public class ActivateAllDisplays : MonoBehaviour
{
    private void OnEnable() => GameManager.instance.OnGameStart.AddListener(EnableCams);
    private void OnDisable() => GameManager.instance.OnGameStart.RemoveListener(EnableCams);

    [SerializeField] private GameObject surveillanceCams_obj;

    void Start()
    {
        Screen.fullScreenMode = FullScreenMode.FullScreenWindow;
        Debug.Log("displays connected: " + Display.displays.Length);
        // Display.displays[0] is the primary, default display and is always ON, so start at index 1.
        // Check if additional displays are available and activate each.

        for (int i = 1; i < Display.displays.Length; i++)
        {
            Display.displays[i].Activate();
        }
    }

    void EnableCams()
    {
        surveillanceCams_obj.SetActive(true);
    }
}
