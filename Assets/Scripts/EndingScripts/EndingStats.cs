using System;
using System.Collections;
using System.Collections.Generic;
using System.Net.NetworkInformation;
using TMPro;
using UnityEngine;

[System.Serializable]
public class dataEntry
{
    public string data;
    public string name;
}
public class EndingStats : MonoBehaviour
{
    public static EndingStats instance;
    private readonly Queue<string> pending = new Queue<string>();
    private Coroutine typing;
    [SerializeField] private TMP_Text textField;
    private List<dataEntry> dataEntries;

    private void Awake()
    {
        if (instance == null) instance = this;

        gameObject.SetActive(false);

    }
    public void AddData()
    {
        dataEntries = GameManager.instance.savedDataEntries;
        AddToLog();
    }

    private void AddToLog()
    {
        string message = string.Empty;

        foreach (var entry in dataEntries) 
        {
            message += $"\n# {entry.name}: {entry.data}";
        }

        pending.Enqueue(message);
        if (typing == null)
        {
            typing = StartCoroutine(TypeQueue());
        }

    }

    private IEnumerator TypeQueue()
    {
        var wait = new WaitForSeconds(0.02f);

        while (pending.Count > 0)
        {
            string message = pending.Dequeue();

            foreach (char c in message)
            {
                textField.text += c;
                SoundManager.Instance.PlaySound2D("Text");
                yield return wait;
            }
        }

        typing = null;
    }

}
