using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;

public class ActivateAllDisplays : MonoBehaviour
{
    private void OnEnable()
    {
        if (GameManager.instance != null) GameManager.instance.OnGameStart.AddListener(EnableCams);
    }
    private void OnDisable() 
    {
        if (GameManager.instance != null) GameManager.instance.OnGameStart.RemoveListener(EnableCams);
    } 

    [SerializeField] private GameObject surveillanceCams_obj;

    void Start()
    {
        Screen.fullScreenMode = FullScreenMode.FullScreenWindow;
        Debug.Log("displays connected: " + Display.displays.Length);

        for (int i = 1; i < Display.displays.Length; i++)
        {
            Display.displays[i].Activate();
        }

        GameManager.instance.OnGameStart.AddListener(EnableCams);

    }

    void EnableCams()
    {
        surveillanceCams_obj.SetActive(true);
    }
}
