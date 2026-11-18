using UnityEngine;

public class EndingType : MonoBehaviour
{
    [SerializeField] private string text;
    private void Start()
    {
        TaskManager.instance.EndingTyping(text);
        SoundManager.Instance.PlaySound2D("AllOfThem");
    }

}
