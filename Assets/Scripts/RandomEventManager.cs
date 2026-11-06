using UnityEngine;

public class RandomEventManager : MonoBehaviour
{
    public static RandomEventManager instance;

    [HideInInspector] public bool eventsEnabled;

    [SerializeField] private float timeBetweenEvents = 60;
    private float eventTimer;
    private bool canEvent;

    private RandomEvent activeEvent;
    private RandomEvent nextEvent;
    [SerializeField] private RandomEvent[] camEvents;

    private void Start()
    {
        canEvent = false;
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
                    QueueEvent();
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
        if (activeEvent != null) 
        {
            activeEvent.gameObject.SetActive(false);
            activeEvent = null;
        }

        if (canEvent) 
        {
            nextEvent.gameObject.SetActive(true);
        }
        else
        {
            Debug.Log("Can't event Yet");
        }
    }

    private void TryCamEvent()
    {
        if (activeEvent != null)
        {
            activeEvent.gameObject.SetActive(false);
            activeEvent = null;
        }

        if (canEvent)
        {
            nextEvent.gameObject.SetActive(true);
        }
        else
        {
            Debug.Log("Can't event Yet");
        }
    }

    private void QueueEvent()
    {
        nextEvent = camEvents[Random.Range(0,camEvents.Length)];

    }



}
