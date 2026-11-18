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


    private readonly Queue<string> pending = new Queue<string>();
    private Coroutine typing;
    [SerializeField] private TMP_Text textField;
    public List<dataEntry> dataEntries;

 
    public void OnEnable()
    {
        
    }

    private void AddData()
    {

    }

    private void AddToLog(string message)
    {
        foreach (var entry in dataEntries) 
        {
            message += $"\n# {entry.name}: {entry.data}\n";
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
