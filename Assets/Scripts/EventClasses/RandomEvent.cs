using Google.Protobuf.WellKnownTypes;
using System.Collections;
using UnityEngine;

public class RandomEvent : MonoBehaviour
{

    [SerializeField] private float eventDuration;
    private void OnEnable() 
    {
        GameManager.instance.LookAtCam.AddListener(RemoveEvent); 
        GameManager.instance.LookAtTerminal.AddListener(StartEvent);
    }
    private void OnDisable() 
    {
        GameManager.instance.LookAtCam.RemoveListener(RemoveEvent);
        GameManager.instance.LookAtTerminal.RemoveListener(StartEvent);
    } 

    private void StartEvent()
    {

    }

    private void RemoveEvent()
    {
        StartCoroutine(DisappearAfterTime());
    }
    
    private IEnumerator DisappearAfterTime()
    {
        Debug.Log("Event is now Closing");
        yield return new WaitForSeconds(eventDuration);
        gameObject.SetActive(false);
    }


}
