using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Net.NetworkInformation;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;

public class TaskManager : MonoBehaviour
{
    [Header("TaskVariables")]
    [SerializeField] private List<TaskData> tasks;
    [SerializeField] private TaskData currentTask;

    [Header("TaskUISceneObjects")]
    [SerializeField] private TMP_Text taskText;
    [SerializeField] private TMP_Text logText;
    [SerializeField] private TMP_InputField answerText;
    private string reportedAnswer;

    private readonly Queue<string> pending = new Queue<string>();
    private Coroutine typing;
    private bool hasDone;

    private void Start()
    {

        GameManager.instance.StateChange_Task.AddListener(UpdateTask);

    }

    public void UpdateTask()
    {
        currentTask = tasks[0];

        taskText.text = currentTask.taskName;
    }


    public void Report(string answer)
    {
        if (!string.IsNullOrEmpty(answer)) 
        {
            if (currentTask != null)
            {
                string cleanAnswer = new string(answer.Where(c => !char.IsControl(c) && c != '\r' && c != '\n').ToArray()).Trim();
                string cleanTarget = currentTask?.taskAnswer != null ? currentTask.taskAnswer.Trim() : string.Empty;

                Debug.Log($"User Answer: '{answer}' (Length: {answer.Length})");
                Debug.Log($"Target Answer: '{currentTask.taskAnswer}' (Length: {currentTask.taskAnswer.Length})");

                if (string.Equals(cleanAnswer, cleanTarget, StringComparison.OrdinalIgnoreCase))
                {
                    AddToLog($"{answer} - CORRECT! :)");
                    tasks.Remove(currentTask);
                }
                else
                {
                    AddToLog($"{answer} - INCORRECT! >:(");
                    tasks.Remove(currentTask);
                }

                EndTask();

                currentTask = null;

            }


            reportedAnswer = null;

        }
    }

    public void SubmitAnswer()
    {
        if (currentTask != null)
        {
            reportedAnswer = answerText.text;

            answerText.text = "";

            Report(reportedAnswer);
        }
        else
        {
            answerText.text = "";
            AddToLog("There are no current Tasks - Please Wait");
        }

    }

    private void AddToLog(string message) 
    {
        pending.Enqueue(message);
        if (typing == null)
        {
            typing = StartCoroutine(TypeQueue());
        }
            
    }

    private IEnumerator TypeQueue()
    {
        var wait = new WaitForSeconds(0.05f);

        while (pending.Count > 0)
        {
            string message = pending.Dequeue();
            logText.text += "\n# ";

            foreach (char c in message)
            {
                logText.text += c;
                yield return wait;
            }
        }

        typing = null;
    }

    private void EndTask()
    {
        hasDone = false;
        StartCoroutine(waitToChange());
    }

    private IEnumerator waitToChange()
    {

        Debug.Log(hasDone);

        if (hasDone)
        {
            hasDone = false;
            GameManager.instance.ChangeState(GameState.Chat);
            
        }
        else
        {
            hasDone = true;
            yield return new WaitForSeconds(3f);
        }

    }

}
