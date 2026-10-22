
using System.Collections;
using UnityEngine;

[RequireComponent(typeof(RectTransform))]
[RequireComponent(typeof(CanvasGroup))]
public class WindowTransition : MonoBehaviour
{
    [Header("Animation")]
    public float duration = 0.2f;
    public float closedScale = 0.85f;

    private RectTransform rectTransform;
    private CanvasGroup canvasGroup;
    private Coroutine animationCoroutine;

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        canvasGroup = GetComponent<CanvasGroup>();
    }

    private void Start()
    {
        // La finestra comença tancada.
        canvasGroup.alpha = 0f;
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;

        rectTransform.localScale = Vector3.one * closedScale;
        gameObject.SetActive(false);
    }

    public void Open()
    {
        if (animationCoroutine != null)
            StopCoroutine(animationCoroutine);

        gameObject.SetActive(true);

        // Posa la finestra al davant de les altres.
        transform.SetAsLastSibling();

        animationCoroutine = StartCoroutine(AnimateWindow(true));
    }

    public void Close()
    {
        if (!gameObject.activeSelf)
            return;

        if (animationCoroutine != null)
            StopCoroutine(animationCoroutine);

        animationCoroutine = StartCoroutine(AnimateWindow(false));
    }

    private IEnumerator AnimateWindow(bool opening)
    {
        float startAlpha = canvasGroup.alpha;
        float endAlpha = opening ? 1f : 0f;

        Vector3 startScale = rectTransform.localScale;
        Vector3 endScale = opening
            ? Vector3.one
            : Vector3.one * closedScale;

        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;

        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(elapsed / duration);

            // Suavitza l'inici i el final de la transició.
            float eased = t * t * (3f - 2f * t);

            canvasGroup.alpha =
                Mathf.Lerp(startAlpha, endAlpha, eased);

            rectTransform.localScale =
                Vector3.Lerp(startScale, endScale, eased);

            yield return null;
        }

        canvasGroup.alpha = endAlpha;
        rectTransform.localScale = endScale;

        if (opening)
        {
            canvasGroup.interactable = true;
            canvasGroup.blocksRaycasts = true;
        }
        else
        {
            gameObject.SetActive(false);
        }

        animationCoroutine = null;
    }
}
