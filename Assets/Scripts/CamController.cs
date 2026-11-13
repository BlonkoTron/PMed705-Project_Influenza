using Newtonsoft.Json.Bson;
using UnityEngine;

public class CamController : MonoBehaviour
{
    [SerializeField] private GameObject SurvCams;
    [SerializeField] private GameObject RoomCams;   

    private void SwitchToRoomCams()
    {
        if (RoomCams != null && SurvCams != null) 
        {
            SurvCams.SetActive(false);
            RoomCams.SetActive(true);
        }

    }


    private void OnEnable()
    {
        if (GameManager.instance != null) { GameManager.instance.ChangeToRoomCam.AddListener(SwitchToRoomCams); }
    }

    private void OnDisable()
    {
        if (GameManager.instance != null) { GameManager.instance.ChangeToRoomCam.RemoveListener(SwitchToRoomCams); }
    }

}
