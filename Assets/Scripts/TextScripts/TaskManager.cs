using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Net.NetworkInformation;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public class TaskManager : MonoBehaviour
{
    [Header("TaskVariables")]
    [SerializeField] private List<TaskData> tasks;
    [SerializeField] private TaskData currentTask;

    [Header("TaskUISceneObjects")]
    [SerializeField] private TMP_Text taskText;
    [SerializeField] private TMP_Text logText;
    [SerializeField] private TMP_InputField answerText;
    [SerializeField] private RectTransform content;
    [SerializeField] private ScrollRect scrollRect;

    private Color baseTextColor;

    private string reportedAnswer;
    private RectTransform viewport;

    private readonly Queue<string> pending = new Queue<string>();
    private Coroutine typing;
    private bool hasDone;

    private Animator animator;

    private void OnEnable() => answerText.onSubmit.AddListener(SubmitAnswer);
    private void OnDisable() => answerText.onSubmit.RemoveListener(SubmitAnswer);

    private void Awake()
    {
        viewport = scrollRect.viewport != null ? scrollRect.viewport : (RectTransform)scrollRect.transform;
        scrollRect.horizontal = false;
        scrollRect.movementType = ScrollRect.MovementType.Clamped;
        scrollRect.vertical = false;
    }

    private void Start()
    {

        animator = GetComponent<Animator>();

        GameManager.instance.StateChange_Task.AddListener(UpdateTask);

        baseTextColor = logText.color;

        taskText.text = "No Current Tasks";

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
                    string hex = ColorUtility.ToHtmlStringRGB(Color.green);
                    AppendLine($"<color=#{hex}>");

                    AddToLog($"{answer} - CORRECT! :)");
                    tasks.Remove(currentTask);
                    animator.SetTrigger("Correct");
                }
                else
                {
                    string hex = ColorUtility.ToHtmlStringRGB(Color.red);
                    AppendLine($"<color=#{hex}>");
                    AddToLog($"{answer} - INCORRECT! >:(");
                    tasks.Remove(currentTask);
                    animator.SetTrigger("Wrong");
                }

                EndTask();

                currentTask = null;

            }


            reportedAnswer = null;

        }
    }

    private void AppendLine(string line)
    {
        logText.text += line;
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
            if (answerText.text.Length > 0)
            {
                answerText.text = "";
                string hex = ColorUtility.ToHtmlStringRGB(baseTextColor);
                AppendLine($"<color=#{hex}>");

                AddToLog("There are no current Tasks - Please Wait");
            }

        }

    }

    public void SubmitAnswer(string text)
    {
        if (currentTask != null)
        {
            reportedAnswer = answerText.text;

            answerText.text = "";

            Report(reportedAnswer);
        }
        else
        {
            
            if (answerText.text.Length > 0)
            {
                answerText.text = "";
                string hex = ColorUtility.ToHtmlStringRGB(baseTextColor);
                AppendLine($"<color=#{hex}>");

                AddToLog("There are no current Tasks - Please Wait");
            }

        }

    }

    private void AddToLog(string message) 
    {
        pending.Enqueue(message);
        if (typing == null)
        {
            typing = StartCoroutine(TypeQueue());
        }

        StartCoroutine(RefreshAndScroll());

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
        taskText.text = "No Current Tasks";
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
    private IEnumerator RefreshAndScroll()
    {
        // Wait a frame so TextMeshPro can calculate its preferred height.
        yield return null;

        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(content);

        // Only allow scrolling once the text is taller than the box.
        bool overflowing = content.rect.height > viewport.rect.height + 0.5f;
        scrollRect.vertical = overflowing;

        // 0 = bottom, 1 = top.
        if (overflowing)
        {
            scrollRect.verticalNormalizedPosition = 0f;
        }
    }
}
