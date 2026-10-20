using UnityEngine;
using UnityEngine.Events;

public enum GameState{
    None,
    Task,
    Chat,
    }

public class GameManager : MonoBehaviour
{
    public static GameManager instance;

    private GameState currentState;

    public UnityEvent StateChange_Chat;
    public UnityEvent StateChange_Task;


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

        //Test Function Maybe should change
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
                break;
        }
    }



}
