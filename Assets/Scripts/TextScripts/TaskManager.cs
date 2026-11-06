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

    private int taskTime;
    private int lastTaskTime;

    private Color baseTextColor;

    private string reportedAnswer;
    private string currentAnswer;     // the answer for the current task (can be set at runtime)
    private bool phoneTaskRunning;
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
        taskTime = 0;
        currentTask = tasks[0];
        taskText.text = currentTask.taskName;
        currentAnswer = currentTask.taskAnswer;

        if (currentTask.phoneTextingTask)
        {
            int wanted = UnityEngine.Random.Range(currentTask.minTexters, Mathf.Max(currentTask.minTexters, currentTask.maxTexters) + 1);
            int texters = NPCBehaviour.StartPhoneTask(wanted);
            phoneTaskRunning = true;
            if (currentTask.answerIsTexterCount) currentAnswer = texters.ToString();
            Debug.Log($"Phone texting task started: {texters} NPCs texting.");
        }

        StartCoroutine(TaskTimer());

    }


    public void Report(string answer)
    {
        if (!string.IsNullOrEmpty(answer)) 
        {
            if (currentTask != null)
            {
                string cleanAnswer = new string(answer.Where(c => !char.IsControl(c) && c != '\r' && c != '\n').ToArray()).Trim();
                string cleanTarget = currentAnswer != null ? currentAnswer.Trim() : string.Empty;

                Debug.Log($"User Answer: '{answer}' (Length: {answer.Length})");
                Debug.Log($"Target Answer: '{cleanTarget}' (Length: {cleanTarget.Length})");

                if (string.Equals(cleanAnswer, cleanTarget, StringComparison.OrdinalIgnoreCase))
                {
                    string hex = ColorUtility.ToHtmlStringRGB(Color.green);
                    AppendLine($"<color=#{hex}>");
                    AddToLog($"{answer} - Data logged, thank you for your co-operation.");
                    tasks.Remove(currentTask);
                    animator.SetTrigger("Correct");
                }
                else
                {
                    string hex = ColorUtility.ToHtmlStringRGB(Color.red);
                    AppendLine($"<color=#{hex}>");
                    AddToLog($"{answer} - Data logged, thank you for your co-operation.");
                    tasks.Remove(currentTask);
                    animator.SetTrigger("Wrong");
                }

                EndTask();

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
        if (phoneTaskRunning)
        {
            NPCBehaviour.EndPhoneTask();
            phoneTaskRunning = false;
        }

        currentTask = null;
        currentAnswer = null;
        StopTimer();
        taskText.text = "No Current Tasks";
        hasDone = false;
        StartCoroutine(waitToChange());
    }

    private IEnumerator waitToChange()
    {
        while (!hasDone) 
        {
            hasDone = true;
            yield return new WaitForSeconds(3f);
        }
        
        hasDone = false;
        GameManager.instance.ChangeState(GameState.Chat);
        Debug.Log("the game is now done");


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

    private void StopTimer()
    {
        StopCoroutine(TaskTimer());
        lastTaskTime = taskTime;
    }

    private IEnumerator TaskTimer()
    {
        while (currentTask != null)
        {
            taskTime++;
            Debug.Log(taskTime);
            yield return new WaitForSeconds(1f);
        }
    }

}
