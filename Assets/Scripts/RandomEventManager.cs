using UnityEngine;

public class RandomEventManager : MonoBehaviour
{
    public static RandomEventManager instance;

    public bool eventsEnabled;
    [Header("ScriptedEvent Objects")]
    [SerializeField] private GameObject cat_Obj;
    [SerializeField] private GameObject dog_Obj;

    [Header("Random Event Settings")]
    [SerializeField] private float timeBetweenEvents = 60;
    [SerializeField] private float eventCooldownReduction = 10;
    private float eventTimer;
    private bool canEvent;

    private RandomEvent activeEvent;
    private RandomEvent nextEvent;
    [SerializeField] private RandomEvent[] camEvents;

    private void Awake()
    {
        if (instance == null) instance = this;
    }

    private void Start()
    {
        canEvent = false;
        if (GameManager.instance != null) GameManager.instance.LookAtTerminal.AddListener(TryCamEvent);

        if (dog_Obj != null) dog_Obj.SetActive(false);
        
        if (cat_Obj != null) cat_Obj.SetActive(false);


    }

    private void FixedUpdate()
    {
        if (eventsEnabled)
        {
            if (!canEvent)
            {
                if (timeBetweenEvents <= eventTimer)
                {
                    if (activeEvent != null)
                    {
                        if (activeEvent.gameObject.activeInHierarchy) 
                        {
                            eventTimer = timeBetweenEvents * 0.5f;
                            return;
                        } 
                    }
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

    private void TryCamEvent()
    {
        if (LookAwayDetector.Instance.IsLookingAway) return;

        if (canEvent)
        {
            if (nextEvent != null) 
            {
                //Debug.Log("Do the event");

                activeEvent = nextEvent;
                activeEvent.gameObject.SetActive(true);
                SoundManager.Instance.PlaySound2D("EventStatic");

                nextEvent = null;

                if (timeBetweenEvents > 30)
                {
                    timeBetweenEvents -= eventCooldownReduction;
                }

                canEvent = false;
                eventTimer = 0;
            }
        }
        else
        {
            //Debug.Log("Can't event Yet");
        }
    }

    private void QueueEvent()
    {

        int rando = Random.Range(0, camEvents.Length);

        nextEvent = camEvents[rando];

        Debug.Log($"{nextEvent} has been queued");

        if (!LookAwayDetector.Instance.IsLookingAway)
        {
            TryCamEvent();
        }
    }

    private void OnDisable()
    {
        if (GameManager.instance != null) GameManager.instance.LookAtTerminal.RemoveListener(TryCamEvent);
    }

    public void EnableDog()
    {
        if (dog_Obj != null) dog_Obj.SetActive(true);
    }

    public void EnableCat()
    {
        if (cat_Obj != null) cat_Obj.SetActive(true);
    }

    /*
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
          */


}
