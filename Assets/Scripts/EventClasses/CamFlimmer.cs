using System.Collections;
using UnityEngine;

public class CamFlimmer : MonoBehaviour
{
    [SerializeField] private GameObject flimmerCanvas;
    [SerializeField] private float flimmerDuration;
    private Coroutine flimmer;

    private void OnEnable()
    {
        StartFlimmer();
    }

    public void StartFlimmer()
    {
        flimmer = StartCoroutine(Flimmer());
    }

    private void OnDisable()
    {
        //if (flimmer != null) StopCoroutine(Flimmer());
    }

    private IEnumerator Flimmer()
    {
        flimmerCanvas.SetActive(true);
        
        yield return new WaitForSeconds(flimmerDuration);
        
        flimmerCanvas.SetActive(false);

    }


}
