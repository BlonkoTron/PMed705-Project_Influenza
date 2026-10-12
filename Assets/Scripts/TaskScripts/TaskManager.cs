using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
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

    private void Start()
    {
        if (tasks.Count > 0) 
        {
            UpdateTask();
        }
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
                    AddToLog(answer + " - CORRECT! :)");
                    tasks.Remove(currentTask);
                }
                else
                {
                    Debug.Log($"Mismatch! User: [{cleanAnswer}] vs Target: [{cleanTarget}]");
                    AddToLog(answer + " - INCORRECT! >:(");
                    tasks.Remove(currentTask);
                }

                currentTask = null;

            }
            else
            {
                AddToLog("There are no current Tasks");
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
        
    }

    private void AddToLog(string message) 
    {
        logText.text += $"\n# {message}";
    }


}
