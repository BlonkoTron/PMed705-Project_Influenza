using UnityEngine;
using UnityEngine.InputSystem.LowLevel;

public class ShadowGurd_RandomEvent : RandomEvent
{
    [SerializeField] private GameObject[] shadowGurds;
    private GameObject chosenGurd;

    private void Start()
    {
        foreach (GameObject gurd in shadowGurds) 
        { 
            if (gurd.activeInHierarchy)
            {
                gurd.SetActive(false);
            }
        }

        gameObject.SetActive(false);

    }

    private void OnEnable()
    {
        if (shadowGurds.Length > 0)
        {

            chosenGurd = shadowGurds[Random.Range(0, shadowGurds.Length)];
            chosenGurd.SetActive(true);
        }

        if (GameManager.instance != null)
        {
            GameManager.instance.LookAtCam.AddListener(RemoveEvent);
                
        }
        
    }

    private void OnDisable()
    {
        if (chosenGurd != null)
        {
            chosenGurd.SetActive(false);
        }

        if (GameManager.instance != null)
        {
            GameManager.instance.LookAtCam.RemoveListener(RemoveEvent);
        }

    }

}
