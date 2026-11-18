using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public class TaskManager : MonoBehaviour
{

    static public TaskManager instance;

    [Header("TaskVariables")]
    [SerializeField] private List<TaskData> tasks;
    [SerializeField] private TaskData currentTask;
    [SerializeField] private int bubbleUpgradeIndex;
    [SerializeField] private int camUpgradeIndex;
    [SerializeField] private GameObject roomObj;
    private int taskNumber;
    private int taskTotal;

    [Header("TaskUISceneObjects")]
    [SerializeField] private TMP_Text taskText;
    [SerializeField] private TMP_Text logText;
    [SerializeField] private TMP_InputField answerText;
    [SerializeField] private RectTransform content;
    [SerializeField] private ScrollRect scrollRect;
    [SerializeField] private GameObject notificationObject;
    [SerializeField] private GameObject taskWindow;

    [Header("Cams")]
    [SerializeField] private GameObject mainCams;
    [SerializeField] private GameObject roomCams;

    [Header("NPC Bubbles (Music Genre Task)")]
    [Tooltip("Optional bubble prefab (e.g. a world-space Canvas with a TMP text). Empty = a simple dark box with white text.")]
    [SerializeField] private GameObject bubblePrefab;
    [Tooltip("Cameras the bubbles face. Each camera sees the bubbles straight on. Empty = every camera.")]
    [SerializeField] private Camera[] bubbleCameras;
    [Tooltip("How far above the NPC's head the bubble floats, in world units.")]
    [SerializeField] private float bubbleHeight = 0.15f;
    [Tooltip("Size of the default bubble. Bigger number = bigger bubble.")]
    [SerializeField] private float bubbleScale = 0.003f;

    private readonly List<NPCBubble> activeBubbles = new List<NPCBubble>();

    private int taskTime;
    private int lastTaskTime;
    public int amountOfCorrectLogs;

    private Color baseTextColor;

    private string reportedAnswer;
    private string currentAnswer;     // the answer for the current task (can be set at runtime)
    private bool phoneTaskRunning;
    private RectTransform viewport;

    private readonly Queue<string> pending = new Queue<string>();
    private Coroutine typing;
    private bool hasDone;

    private Animator animator;
    private bool hasPlayedVoice;

    private bool StartEnd;
    private void OnEnable() 
    {
        answerText.onSubmit.AddListener(SubmitAnswer);
        if (GameManager.instance != null) GameManager.instance.ChangeToRoomCam.AddListener(SwitchCams);
    } 
    private void OnDisable() 
    { 
        answerText.onSubmit.RemoveListener(SubmitAnswer);
        if (GameManager.instance != null) GameManager.instance.ChangeToRoomCam.RemoveListener(SwitchCams);
    }

    private void Awake()
    {
        if (instance == null) instance = this;
   
        viewport = scrollRect.viewport != null ? scrollRect.viewport : (RectTransform)scrollRect.transform;
        scrollRect.horizontal = false;
        scrollRect.movementType = ScrollRect.MovementType.Clamped;
        scrollRect.vertical = false;
    }

    private void Start()
    {
        StartEnd = false;
        animator = GetComponent<Animator>();
        GameManager.instance.StateChange_Task.AddListener(UpdateTask);
        if (GameManager.instance != null) GameManager.instance.ChangeToRoomCam.AddListener(SwitchCams);

        baseTextColor = logText.color;
        taskText.text = "No Current Tasks";

        taskTotal = tasks.Count;

    }

    public void UpdateTask()
    {
        taskTime = 0;

        if (tasks == null || tasks.Count == 0)
        {
            currentTask = null;
            currentAnswer = null;
            taskText.text = "No Current Tasks";
            RemoveNotification();
            return;
        }

        currentTask = tasks[0];
        currentAnswer = currentTask.taskAnswer;

        taskText.text = currentTask.taskName;

        CreateNotification();

        if (currentTask.taskVoiceLine != null && taskWindow.activeInHierarchy)
        {
            hasPlayedVoice = true;
            SoundManager.Instance.PlaySound2D(currentTask.taskVoiceLine);
        }

        if (currentTask.phoneTextingTask)
        {
            int wanted = UnityEngine.Random.Range(
                currentTask.minTexters,
                Mathf.Max(currentTask.minTexters, currentTask.maxTexters) + 1
            );

            int texters = NPCBehaviour.StartPhoneTask(wanted);
            phoneTaskRunning = true;

            if (currentTask.answerIsTexterCount)
                currentAnswer = texters.ToString();
        }

        if (currentTask.musicGenreTask)
        {
            ShowGenreBubbles(currentTask);
        }

        if (currentTask.relationShipStatusTask)
        {
            ShowRelationBubbles(currentTask);
        }

        taskNumber++;

        CheckForUpgrade(taskNumber);

        if (taskWindow.activeInHierarchy) 
        {
            if (StartEnd)
            {
                GameManager.instance.EndGameSequence.Invoke();
                StartEnd = false;
            }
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
                    amountOfCorrectLogs++;
                }

                if (currentTask.logOverride != string.Empty && currentTask.logOverrideVoice != null)
                {
                    SoundManager.Instance.StopPlaying();
                    AddToLog($"\n#{answer} - Data logged, {currentTask.logOverride}");
                    SoundManager.Instance.PlaySound2D(currentTask.logOverrideVoice);
                }
                else
                {
                    SoundManager.Instance.StopPlaying();
                    AddToLog($"\n#{answer} - Data logged, thank you for your co-operation.");
                    SoundManager.Instance.PlaySound2D("DataLog");
                }


                tasks.Remove(currentTask);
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

                AddToLog("\n# There are no current Tasks - Please Wait");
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

    private void CheckForUpgrade(int index)
    {
        if (index == bubbleUpgradeIndex)
        {
            SoundManager.Instance.PlaySound2D("SystemUpgrade");
        }

        if (index == camUpgradeIndex)
        {
            roomObj.SetActive(true);
            Debug.Log("switchTheCamsToHomeCams");
            GameManager.instance.ChangeToRoomCam.Invoke();
            SoundManager.Instance.PlaySound2D("SystemUpgrade");
        }

        if (index == taskTotal)
        {
            StartEnd = true;
        }

    }

    private IEnumerator TypeQueue()
    {
        var wait = new WaitForSeconds(0.05f);

        while (pending.Count > 0)
        {
            string message = pending.Dequeue();

            foreach (char c in message)
            {
                logText.text += c;
               //SoundManager.Instance.PlaySound2D("Text");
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

        ClearBubbles();

        currentTask = null;
        currentAnswer = null;

        RemoveNotification();

        StopTimer();

        taskText.text = "No Current Tasks";
        hasDone = false;

        StartCoroutine(waitToChange());

        hasPlayedVoice = false;

    }

    // Gives random NPCs a bubble with a music genre, using the counts set on the task.
    private void ShowGenreBubbles(TaskData task)
    {
        ClearBubbles();

        var npcs = new List<NPCBehaviour>(NPCBehaviour.All);
        for (int i = npcs.Count - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            (npcs[i], npcs[j]) = (npcs[j], npcs[i]);
        }

        int next = 0;
        foreach (var entry in task.genres)
        {
            for (int n = 0; n < entry.npcCount; n++)
            {
                if (next >= npcs.Count)
                {
                    Debug.LogWarning($"Music genre task: not enough NPCs in the scene ({npcs.Count}) for all the genres.");
                    return;
                }
                var npc = npcs[next++];
                activeBubbles.Add(NPCBubble.Create(npc.transform, entry.genre, bubblePrefab, bubbleCameras,bubbleHeight, bubbleScale));
                Debug.Log($"Music genre task: {npc.name} listens to {entry.genre}.");
            }
        }
    }

    private void ShowRelationBubbles(TaskData task)
    {
        ClearBubbles();

        var npcs = new List<NPCBehaviour>(NPCBehaviour.All);
        for (int i = npcs.Count - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            (npcs[i], npcs[j]) = (npcs[j], npcs[i]);
        }

        int next = 0;
        foreach (var entry in task.relationshipStatus)
        {
            for (int n = 0; n < entry.npcCount; n++)
            {
                if (next >= npcs.Count)
                {
                    return;
                }
                var npc = npcs[next++];
                activeBubbles.Add(NPCBubble.Create(npc.transform, entry.relationshipStatus, bubblePrefab, bubbleCameras, bubbleHeight, bubbleScale));
                Debug.Log($"Relationship Status of: {npc.name} added and is {entry.relationshipStatus}.");
            }
        }
    }


    private void ClearBubbles()
    {
        foreach (var b in activeBubbles)
            if (b != null) Destroy(b.gameObject);
        activeBubbles.Clear();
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
            yield return new WaitForSeconds(1f);
        }
    }

   private void CreateNotification()
    {

        SoundManager.Instance.PlaySound2D("TaskNotification");

        if (taskWindow.activeInHierarchy) return;

        notificationObject.SetActive(true);
    }

    public void RemoveNotification()
    {
        ChatManager.instance.CloseChat();

        notificationObject.SetActive(false);
    }

    public void PlayOnOpenFirstTime()
    {
        if (currentTask != null)
        {
            if (currentTask.taskVoiceLine != null && !hasPlayedVoice)
            {
                hasPlayedVoice = true;
                SoundManager.Instance.PlaySound2D(currentTask.taskVoiceLine);
            }
        }

        if (StartEnd)
        {
            GameManager.instance.EndGameSequence.Invoke();
            StartEnd = false;
        }

    }

    private void SwitchCams()
    {
        mainCams.SetActive(false);
        roomCams.SetActive(true);
    }
    public void CloseTaskWindow()
    {
        if (taskWindow.activeInHierarchy) taskWindow.SetActive(false);
    }

    public void EndingTyping(string text)
    {
        AddToLog(text);
    }

}
