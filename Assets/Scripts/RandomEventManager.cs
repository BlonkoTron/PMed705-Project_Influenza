using UnityEngine;

public class RandomEventManager : MonoBehaviour
{
    [HideInInspector] public bool eventsEnabled;

    [SerializeField] private float timeBetweenEvents = 60;
    private float eventTimer;
    private bool canEvent;

    private RandomEvent nextEvent;
    [SerializeField] private RandomEvent[] camEvents;
    [SerializeField] private RandomEvent[] terminalEvents;

    private void Start()
    {
        canEvent = false;
        GameManager.instance.LookAtCam.AddListener(TryTerminalEvent);
        GameManager.instance.LookAtTerminal.AddListener(TryCamEvent);
    }

    private void FixedUpdate()
    {
        if (eventsEnabled)
        {
            if (!canEvent)
            {
                if (timeBetweenEvents <= eventTimer)
                {
                    canEvent = true;
                }
                else
                {
                    eventTimer += Time.fixedDeltaTime;
                }
            }

        }
    }

    private void TryTerminalEvent()
    {
        if (canEvent) 
        {
            Debug.Log("were gonna Change something on the terminal");
        }
        else
        {
            Debug.Log("Can't event Yet");
        }
    }

    private void TryCamEvent()
    {
        if (canEvent) 
        {
            Debug.Log("were gonna Change something on the Cameras");
        }
        else
        {
            Debug.Log("Can't event Yet");
        }
    }

    private void QueueEvent()
    {

    }

}
