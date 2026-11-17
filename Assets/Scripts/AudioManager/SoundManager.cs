using System.Collections;
using UnityEngine;

public class SoundManager : MonoBehaviour
{
    public static SoundManager Instance;

    [SerializeField] private SoundLibrary sfxLibrary;
    [SerializeField] private AudioSource sfx2DSource;
    [SerializeField] private AudioSource ambianceSoundSource;
    [SerializeField] private AudioClip ambianceSound;
    [SerializeField] private float minInterval = 50f;
    [SerializeField] private float maxInterval = 70f;
    private void Awake()
    {
        if (Instance != null)
        {
            Destroy(gameObject);
        }
        else
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
    }

    private void Start()
    {
        PlayAmbiance(ambianceSound);
    }

    public void PlaySound3D(AudioClip clip, Vector3 pos)
    {
        if (clip != null)
        {
            AudioSource.PlayClipAtPoint(clip, pos);
        }
    }

    public void PlaySound3D(string soundName, Vector3 pos)
    {
        PlaySound3D(sfxLibrary.GetClipFromName(soundName), pos);
    }

    public void PlaySound2D(AudioClip clip)
    {
        sfx2DSource.PlayOneShot(clip);
    }

    public void PlaySound2D(string soundName)
    {
        sfx2DSource.PlayOneShot(sfxLibrary.GetClipFromName(soundName));
    }

    public void PlayAmbiance(AudioClip clip)
    {
        if (clip != null && ambianceSoundSource != null)
        {
            ambianceSoundSource.loop = true;
            ambianceSoundSource.PlayOneShot(clip);

            StartCoroutine(RandomAmbiance());

        }
    }

    public void StopPlaying()
    {
        sfx2DSource.Stop();
    }
    private IEnumerator RandomAmbiance()
    {
        while (true)
        {
            float wait = Random.Range(minInterval, maxInterval);

            PlaySound2D("AmbianceBeep");

            yield return new WaitForSeconds(wait);
            
        }
    }

}
