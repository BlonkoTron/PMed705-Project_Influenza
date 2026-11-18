using System.Collections;
using UnityEngine;

public class CamFlimmer : MonoBehaviour
{
    [SerializeField] private GameObject flimmerCanvas;
    [SerializeField] private float flimmerDuration;

    private void OnEnable()
    {
        StartFlimmer();
    }

    public void StartFlimmer()
    {
        StartCoroutine(Flimmer());
    }

    private void OnDisable()
    {
        StopCoroutine(Flimmer());
    }

    private IEnumerator Flimmer()
    {
        flimmerCanvas.SetActive(true);
        
        yield return new WaitForSeconds(flimmerDuration);
        
        flimmerCanvas.SetActive(false);

    }


}
