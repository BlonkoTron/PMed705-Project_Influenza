using UnityEngine;

public class EndingType : MonoBehaviour
{
    [SerializeField] private string text;
    [SerializeField] private AudioClip sound;
    private void Start()
    {
        if (text != string.Empty) TaskManager.instance.EndingTyping(text);

        if (sound != null) SoundManager.Instance.PlaySound2D(sound);
    }

}
