
using UnityEngine;

public class StartScreenController : MonoBehaviour
{
    public GameObject startScreen;
    public GameObject desktopCanvas;

    void Start()
    {
        startScreen.SetActive(true);
        desktopCanvas.SetActive(false);
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Return) ||
            Input.GetKeyDown(KeyCode.KeypadEnter))
        {
            startScreen.SetActive(false);
            desktopCanvas.SetActive(true);
        }
    }
}
