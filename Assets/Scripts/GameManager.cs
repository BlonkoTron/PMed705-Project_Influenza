using MathNet.Numerics;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Events;

public enum GameState
{
    None,
    Task,
    Chat,
}
public class GameManager : MonoBehaviour
{
    [Header("Debug")]
    [SerializeField] private bool EndGame;

    public static GameManager instance;

    public UnityEvent OnGameStart;
    public UnityEvent StateChange_Chat;
    public UnityEvent StateChange_Task;
    public UnityEvent ChangeToRoomCam;
    public UnityEvent ChangeToVideo;
    public UnityEvent EndGameSequence;

    public UnityEvent LookAtCam;
    public UnityEvent LookAtTerminal;

    public List<string> savedPlayerAnswers;

    public List<dataEntry> savedDataEntries;

    public int numberOfSwitchingScreens;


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

        EndGameSequence.AddListener(EndGameSeqMethod);

    }
    private void Update()
    {
        if (EndGame)
        {
            EndGame = false;
            EndGameSequence.Invoke();
        }
    }
    public void StartGame()
    {
        OnGameStart.Invoke();
        ChangeState(GameState.Chat);
    }

    public void ChangeState(GameState state) 
    {
        switch (state)
        {
            case GameState.Chat:
                
                StateChange_Chat.Invoke();
                break;
            case GameState.Task:
                StateChange_Task?.Invoke();

                break;
        }

        Debug.Log($"Changing Gamestate to {state}");
    }

    private void OnDisable()
    {
        EndGameSequence.RemoveAllListeners();
    }
    private void EndGameSeqMethod()
    {
        int timeLooked = Mathf.RoundToInt(LookAwayDetector.Instance.timeSpentLooking);

        CreateEntry($"{timeLooked} Seconds", "Time Spent Looking at Cameras");

        CreateEntry($"{TaskManager.instance.amountOfCorrectLogs}/6","Correctly Completed Tasks");

        ChangeToVideo.Invoke();
    }

    public void CreateEntry(string answer, string catName)
    {
        dataEntry newEntry = new dataEntry();

        newEntry.name = catName;
        newEntry.data = answer;

        savedDataEntries.Add(newEntry);

    }

}
