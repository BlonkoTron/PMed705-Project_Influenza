using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "TaskData", menuName = "Scriptable Objects/TaskData")]
public class TaskData : ScriptableObject
{
    public string taskName;
    public string taskAnswer;
    public string logOverride;

    public AudioClip taskVoiceLine;
    public AudioClip logOverrideVoice;


    [Header("Phone Texting Task")]
    [Tooltip("While this task is active, only a few random NPCs use their phones (often); the rest don't use them at all.")]
    public bool phoneTextingTask;
    [Tooltip("Fewest NPCs that will be texting.")]
    public int minTexters = 3;
    [Tooltip("Most NPCs that will be texting. Same as Min Texters = always that many.")]
    public int maxTexters = 3;
    [Tooltip("Use the number of texting NPCs as the answer, instead of Task Answer above.")]
    public bool answerIsTexterCount = true;

    [Header("Music Genre Task")]
    [Tooltip("While this task is active, random NPCs show a bubble with the music genre they listen to.")]
    public bool musicGenreTask;
    [Tooltip("Each genre and how many NPCs get it. NPCs are picked at random each time the task starts.")]
    public List<GenreEntry> genres = new List<GenreEntry>
    {
        new GenreEntry { genre = "Rock music", npcCount = 2 },
        new GenreEntry { genre = "Pop music", npcCount = 2 },
        new GenreEntry { genre = "Electronic", npcCount = 1 },
        new GenreEntry { genre = "Techno", npcCount = 1 },
        new GenreEntry { genre = "Alternative/Indie", npcCount = 1 },
    };

    [Header("Music Genre Task")]
    [Tooltip("While this task is active, random NPCs show a bubble with the music genre they listen to.")]
    public bool relationShipStatusTask;
    [Tooltip("Each genre and how many NPCs get it. NPCs are picked at random each time the task starts.")]
    public List<RelationshipStatus> relationshipStatus = new List<RelationshipStatus>
    {
        new RelationshipStatus { relationshipStatus = "Single", npcCount = 3 },
        new RelationshipStatus { relationshipStatus = "Its Complicated", npcCount = 1 },
        new RelationshipStatus { relationshipStatus = "In Relationship", npcCount = 2 },
        new RelationshipStatus { relationshipStatus = "Married", npcCount = 1 },
    };

    [System.Serializable]
    public class GenreEntry
    {
        public string genre;
        [Min(0)] public int npcCount = 1;
    }

    [System.Serializable]
    public class RelationshipStatus
    {
        public string relationshipStatus;
        [Min(0)] public int npcCount = 1;
    }

}
