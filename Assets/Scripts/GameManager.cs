using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public enum GameState
{
    None,
    Task,
    Chat,
}

public enum EventType 
{ 
    test,
}

public class GameManager : MonoBehaviour
{
    public static GameManager instance;

    private GameState currentState;

    private List<EventType> eventPool;

    public UnityEvent OnGameStart;
    public UnityEvent StateChange_Chat;
    public UnityEvent StateChange_Task;
    public UnityEvent ChangeToRoomCam;
    public UnityEvent ChangeToVideo;


    public UnityEvent LookAtCam;
    public UnityEvent LookAtTerminal;

    public List<string> savedPlayerAnswers;

    private bool firstTaskDone;


    public int numberOfSwitchingScreens;

    [SerializeField] private bool Start;

    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
        }
        else 
        {
            Destroy(this);
        }
    }

    private void Update()
    {
        if (Start)
        {
            Start = false;
            StartGame();
        }
    }

    public void StartGame()
    {
        OnGameStart.Invoke();
        ChangeState(GameState.Chat);
    }

    public void ChangeState(GameState state) 
    {
        currentState = state;

        switch (state)
        {
            case GameState.Chat:
                
                StateChange_Chat.Invoke();
                break;
            case GameState.Task:
                StateChange_Task?.Invoke();

                if (firstTaskDone) 
                { 
                    RandomEventManager.instance.eventsEnabled = true;
                }
                else
                {
                    firstTaskDone = true;
                }
                break;
        }

        Debug.Log($"Changing Gamestate to {state}");
    }

    private void PickAnEvent()
    {
        EventType randomEvent = eventPool[Random.Range( 0, eventPool.Count )];

        switch (randomEvent) 
        {
            case EventType.test:
                //This shit sucks :D
                    break;
                
        }

    }

}
