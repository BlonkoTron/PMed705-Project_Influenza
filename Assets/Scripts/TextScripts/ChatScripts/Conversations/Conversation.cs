using UnityEngine;

[CreateAssetMenu(fileName = "Conversation", menuName = "Scriptable Objects/Conversation")]

public class Conversation : ScriptableObject
{
    public string[] npcLines;
    public int SaveAnswerOnQuestion = 0;
    public AnswerType answerType;
}

public enum AnswerType
{
    None,
    Number,
    Color,
    Animal,
}
