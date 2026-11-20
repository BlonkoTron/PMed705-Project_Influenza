using UnityEngine;

[CreateAssetMenu(fileName = "Conversation", menuName = "Scriptable Objects/Conversation")]

public class Conversation : ScriptableObject
{
    public string[] npcLines;
    public int SaveAnswerOnQuestion = 0;
    public AnswerType answerType;
    public string answerLabel;

    public bool hasVoice;
    public VoiceLinesInConvo[] voiceLines;

}

public enum AnswerType
{
    None,
    Number,
    Color,
    Animal,
}

[System.Serializable]
public struct VoiceLinesInConvo
{
    public int lineIndex;
    public AudioClip voiceClip;
}

