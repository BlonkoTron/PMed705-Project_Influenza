using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class ChatManager : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private TMP_Text logText;
    [SerializeField] private TMP_InputField inputField;

    [Header("Settings")]
    [SerializeField] private float delayTime = 0.05f;
    [SerializeField] private string npcName = "CoWorker - Kyle";
    [SerializeField] private Color npcColor = new Color(0.3f, 1f, 0.4f);
    [SerializeField] private string playerName = "You";
    [SerializeField] private Color playerColor = new Color(0.3f, 1f, 0.4f);

    [Header("NPC conversations (in order plz)")]
    [SerializeField] private Conversation[] npcConversations;
    private Conversation currentConvo;
    private int convoIndex;
    [TextArea(1, 3)]
    [SerializeField] private string[] npcLines;

    private List<string> PlayerAnswers = new List<string>();

    private int index;
    private bool busy;
    private bool convoStarted;

    private void OnEnable() => inputField.onSubmit.AddListener(OnSubmit);
    private void OnDisable() => inputField.onSubmit.RemoveListener(OnSubmit);

    private void Start()
    {
        convoIndex = 0;
        convoStarted = false;
        logText.text = string.Empty;
        GameManager.instance.StateChange_Chat.AddListener(StartNextConvo);
        

    }

    private void StartNextConvo() 
    {
        if (!convoStarted)
        {
            convoStarted = true;

            currentConvo = npcConversations[convoIndex];

            npcLines = currentConvo.npcLines;

            convoIndex++;

            StartCoroutine(NpcSay());
        }
       
    }

    private void OnSubmit(string text)
    {
        if (busy) return;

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

        string line = $"{npcName}: " +npcLines[index++];
        var wait = new WaitForSeconds(0.05f);

        string hex = ColorUtility.ToHtmlStringRGB(npcColor);

        AppendLine($"<color=#{hex}># ");
        foreach (char c in line)
        {
            logText.text += c;
            yield return wait;
        }
        logText.text += "</color>";

        if (index >= npcLines.Length)
        {
            EndChat();
            index = 0;
            convoStarted = false;
            yield break;
        }

        busy = false;
        inputField.interactable = true;
        inputField.ActivateInputField();
    }

    private IEnumerator PlayerSay(string text)
    {
        busy = true;
        inputField.interactable = false;

        var wait = new WaitForSeconds(delayTime);

        string line = $"{playerName}: " + text;

        string hex = ColorUtility.ToHtmlStringRGB(playerColor);

        AppendLine($"<color=#{hex}># ");
        foreach (char c in line)
        {
            logText.text += c;
            yield return wait;
        }
        logText.text += "</color>";

        if (currentConvo.SaveAnswerOnQuestion == index)
        {
            Debug.Log($"answer {text} has been added to log");
            PlayerAnswers.Add(text);
        }

        if (index <= npcLines.Length)
        {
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
        GameManager.instance.ChangeState(GameState.Task);
    }

}
