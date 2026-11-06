using UnityEngine;

[CreateAssetMenu(fileName = "TaskData", menuName = "Scriptable Objects/TaskData")]
public class TaskData : ScriptableObject
{
    public string taskName;
    public string taskAnswer;

    [Header("Phone Texting Task")]
    [Tooltip("While this task is active, only a few random NPCs use their phones (often); the rest don't use them at all.")]
    public bool phoneTextingTask;
    [Tooltip("Fewest NPCs that will be texting.")]
    public int minTexters = 3;
    [Tooltip("Most NPCs that will be texting. Same as Min Texters = always that many.")]
    public int maxTexters = 3;
    [Tooltip("Use the number of texting NPCs as the answer, instead of Task Answer above.")]
    public bool answerIsTexterCount = true;
}
