using UnityEngine;

public class EndingType : MonoBehaviour
{
    [SerializeField] private string text;
    [SerializeField] private AudioClip sound;
    private void Start()
    {
        TaskManager.instance.EndingTyping(text);
        SoundManager.Instance.PlaySound2D(sound);
    }

}
