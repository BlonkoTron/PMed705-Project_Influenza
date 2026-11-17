using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;


public class ChatManager : MonoBehaviour
{
    static public ChatManager instance;

    [Header("UI")]
    [SerializeField] private TMP_Text logText;
    [SerializeField] private RectTransform content;
    [SerializeField] private ScrollRect scrollRect;
    [SerializeField] private TMP_InputField inputField;
    [SerializeField] private GameObject chatWindow;
    [SerializeField] private GameObject notificationObject;
    [SerializeField] private TMP_Text statusText;

    [Header("Settings")]
    [SerializeField] private int startEventAfterConvo = 3;
    [SerializeField] private int colorAnswerIndex = 3;
    [SerializeField] private int animalAnswerIndex = 4;
    [SerializeField] private float delayTime = 0.05f;
    [SerializeField] private float waitTime = 1f;
    [SerializeField] private string npcName = "CoWorker - Kyle";
    [SerializeField] private Color npcColor = new Color(0.3f, 1f, 0.4f);
    public string playerName = "You";
    [SerializeField] private Color playerColor = new Color(0.3f, 1f, 0.4f);
    [SerializeField] private Color systemColor = new Color(1f, 1f, 1f);
    [SerializeField] private int soundDelay = 3;

    [Header("NPC conversations (in order plz)")]
    [SerializeField] private Conversation[] npcConversations;
    private Conversation currentConvo;
    private int convoIndex;
    [TextArea(1, 3)]
    [SerializeField] private string[] npcLines;
    
    private int index;
    private int voiceIndex;
    private bool busy;
    private bool convoStarted;
    private int soundCount;

    private RectTransform viewport;

    private void OnEnable() => inputField.onSubmit.AddListener(OnSubmit);
    private void OnDisable() => inputField.onSubmit.RemoveListener(OnSubmit);

private static readonly Dictionary<string, Color> colorWords = new Dictionary<string, Color>(StringComparer.OrdinalIgnoreCase)
{
    { "red", Color.red },
    { "blue", Color.blue },
    { "green", Color.green },
    { "yellow", Color.yellow },
    { "orange", new Color(1f, 0.5f, 0f) },
    { "purple", new Color(0.6f, 0.2f, 0.8f) },
    { "white", Color.white },
    { "black", Color.black },
    { "grey", Color.grey },
    { "gray", Color.gray },
};

private static readonly Dictionary<string, int> animalWords = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
{
    {"cat", 0},
    { "cats", 0 },
    {"dog", 1},
    { "dogs", 1 }
};

    private void Awake()
    {
        if (ChatManager.instance == null) { instance = this; }
        
        viewport = scrollRect.viewport != null ? scrollRect.viewport : (RectTransform)scrollRect.transform;
        scrollRect.horizontal = false;
        scrollRect.movementType = ScrollRect.MovementType.Clamped;
        scrollRect.vertical = false;
    }

    private void Start()
    {
        convoIndex = 0;
        convoStarted = false;
        logText.text = string.Empty;
        GameManager.instance.StateChange_Chat.AddListener(StartNextConvo);
    }

    private void StartNextConvo()
    {
        if (!convoStarted && convoIndex < npcConversations.Length)
        {
            convoStarted = true;

            CreateNotification();

            currentConvo = npcConversations[convoIndex];
            npcLines = currentConvo.npcLines;

            convoIndex++;

            statusText.text = "Status: Online";

            if (currentConvo.hasVoice)
            {
                voiceIndex = 0;
            }

            StartCoroutine(NpcSay());
        }
    }

    private void OnSubmit(string text)
    {
        if (busy) return;

        StartCoroutine(RefreshAndScroll());

        text = text.Trim();
        if (text.Length == 0)
        {
            inputField.ActivateInputField();
            return;
        }

        busy = true;
        inputField.text = string.Empty;
        StartCoroutine(PlayerSay(text));
    }

    public void SendChat()
    {
        OnSubmit(inputField.text);
    }

    private IEnumerator NpcSay()
    {
        busy = true;
        inputField.interactable = false;

        if (index >= npcLines.Length)
        {
            EndChat();
            index = 0;
            convoStarted = false;

            yield break;
        }

        string line = npcLines[index++];

        line = line.Replace("{playerName}", playerName);

        var wait = new WaitForSeconds(delayTime);

        string hex = ColorUtility.ToHtmlStringRGB(npcColor);

        AppendLine($"\n<color=#{hex}># {npcName}:\n ");

        SoundManager.Instance.PlaySound2D("Notification");

        if (currentConvo.hasVoice && chatWindow.activeInHierarchy)
        {
            if (voiceIndex <= currentConvo.voiceLines.Length - 1)
            {
                if (index == currentConvo.voiceLines[voiceIndex].lineIndex - 1)
                {
                    SoundManager.Instance.PlaySound2D(currentConvo.voiceLines[voiceIndex].voiceClip);
                    voiceIndex++;
                }
            }
        }

        foreach (char c in line)
        {
            if (c.ToString() == "|")
            {
                logText.text += "\n";
                yield return new WaitForSeconds(waitTime);
                AppendLine($"<color=#{hex}># {npcName}: \n");
                SoundManager.Instance.PlaySound2D("Notification");
                continue;
            }

            if (chatWindow.activeInHierarchy && soundCount <= 0)
            {
                SoundManager.Instance.PlaySound2D("Text");
                soundCount = soundDelay;
            }
            else
            {
                soundCount--;
            }

            logText.text += c;
            StartCoroutine(RefreshAndScroll());
            yield return wait;
            continue;
        }

        if (index >= npcLines.Length)
        {
            EndChat();
            StartCoroutine(RefreshAndScroll());
            index = 0;
            convoStarted = false;
            yield break;
        }

        StartCoroutine(RefreshAndScroll());
        busy = false;
        inputField.interactable = true;
        inputField.ActivateInputField();
    }

    private IEnumerator PlayerSay(string text)
    {
        busy = true;
        inputField.interactable = false;

        var wait = new WaitForSeconds(delayTime);

        string hex = ColorUtility.ToHtmlStringRGB(playerColor);

        AppendLine($"\n<color=#{hex}># {playerName}:\n");
        foreach (char c in text)
        {
            if (chatWindow.activeInHierarchy && soundCount <= 0)
            {
                SoundManager.Instance.PlaySound2D("Text");
                soundCount = soundDelay;
            }
            else
            {
                soundCount--;
            }

            logText.text += c;
            StartCoroutine(RefreshAndScroll());
            yield return wait;
        }
        logText.text += "</color>";

        if (currentConvo.SaveAnswerOnQuestion == index)
        {
            Debug.Log($"answer {text} has been added to log");
            
            GameManager.instance.savedPlayerAnswers.Add(text);
        }

        if (index <= npcLines.Length)
        {
            StartCoroutine(RefreshAndScroll());
            StartCoroutine(NpcSay());
            yield break;
        }

        busy = false;
    }

    private void AppendLine(string line)
    {
        if (logText.text.Length > 0)
            logText.text += "\n";
        logText.text += line;
    }

    private void EndChat()
    {
        string hex = ColorUtility.ToHtmlStringRGB(systemColor);

        AppendLine($"\n <color=#{hex}>{npcName} left");
        statusText.text = "Status: Offline";

        if (convoIndex == startEventAfterConvo)
        {
            RandomEventManager.instance.eventsEnabled = true;
        }

        CommitAnswer();
        GameManager.instance.ChangeState(GameState.Task);
    }

    private void CommitAnswer()
    {
        switch (currentConvo.answerType)
        {
            case AnswerType.Number:
                break;
            case AnswerType.Color:
                ColorCheck(GameManager.instance.savedPlayerAnswers[colorAnswerIndex]);
                break;
            case AnswerType.Animal:
                AnimalCheck(GameManager.instance.savedPlayerAnswers[animalAnswerIndex]);
                break;
        }
    }

    private void ColorCheck(string text)
    {
        string cleanAnswer = new string(text.Where(c => !char.IsControl(c) && CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.Format).ToArray()).Trim();

        cleanAnswer.ToLowerInvariant();

        if (TryGetColor(cleanAnswer, out string colorName, out Color picked))
        {
            playerColor = picked;
            Debug.Log($"Player chose {colorName} ({picked})");

            /*
            switch (colorName)
            {
                case "red":
                    
                    break;
                case "green":
                    
                    break;
                case "blue":

                    break;
                case "yellow":

                    break;
                case "orange":

                    break;
                case "purple":

                    break;
                case "black":

                    break;
                case "white":

                    break;
                case "grey":

                    break;
                case "gray":
                    break;

            }
            */
        }
    }

    private void AnimalCheck(string text)
    {
        string cleanAnswer = new string(text.Where(c => !char.IsControl(c) && CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.Format).ToArray()).Trim();

        cleanAnswer.ToLowerInvariant();

        Debug.Log($"Player Chose: {cleanAnswer}");

        int choice = TryGetAnimalValue(cleanAnswer, out choice);

        switch (choice)
        {
            case 0:
                Debug.Log("System Recognises Cat as Answer");
                RandomEventManager.instance.EnableCat();
                break;
            case 1:
                Debug.Log("System Recognises Dog as Answer");
                RandomEventManager.instance.EnableDog();
                break;
            default:
                Debug.Log("This shit aint no Animal");

                int rando = UnityEngine.Random.Range(0, 2);
                if (rando == 0) RandomEventManager.instance.EnableCat();
                if (rando == 1) RandomEventManager.instance.EnableDog();

                break;
        }

    }

    private int TryGetAnimalValue(string text, out int value)
    {
        foreach (string word in text.Split(' ', ',', '.', '!', '?'))
        {
            if (animalWords.TryGetValue(word, out value))
            { 
                return value;
            }
        }

        value = -1;
        return -1;

    }

    private bool TryGetColor(string text, out string colorName, out Color color)
    {
        foreach (string word in text.Split(' ', ',', '.', '!', '?'))
        {
            if (colorWords.TryGetValue(word, out color))
            {
                colorName = word.ToLowerInvariant();   // "RED" -> "red"
                return true;
            }
        }

        colorName = null;
        color = default;
        return false;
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

    private void CreateNotification()
    {
        if (!notificationObject.activeInHierarchy)
        {
            notificationObject.SetActive(true);
        }
    }

    public void RemoveNotification()
    {
        if (notificationObject.activeInHierarchy) 
        {
            notificationObject.SetActive(false);
        }
    }
    public void OpenChat()
    {
        StartCoroutine(RefreshAndScroll());

        if (currentConvo.hasVoice && chatWindow.activeInHierarchy)
        {
            if (voiceIndex <= currentConvo.voiceLines.Length - 1)
            {
                if (index == currentConvo.voiceLines[voiceIndex].lineIndex - 1)
                {
                    SoundManager.Instance.PlaySound2D(currentConvo.voiceLines[voiceIndex].voiceClip);
                    voiceIndex++;
                }
            }
        }

        RemoveNotification();
    }

}
