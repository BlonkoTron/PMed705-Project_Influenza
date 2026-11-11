
using System.Collections;
using TMPro;
using UnityEngine;

public class StartScreenController : MonoBehaviour
{
    public GameObject startScreen;
    public GameObject rulesScreen;
    [SerializeField] private GameObject loginScreen;
    public GameObject desktopScreen;
    public TMP_Text rulesText;

    public float typingSpeed = 0.04f;

    private bool isTyping;
    private Coroutine typingCoroutine;

    void Start()
    {
        startScreen.SetActive(true);
        rulesScreen.SetActive(false);
        desktopScreen.SetActive(false);
    }

    void Update()
    {
        if (!Input.GetKeyDown(KeyCode.Return) &&
            !Input.GetKeyDown(KeyCode.KeypadEnter))
            return;

        if (startScreen.activeSelf)
        {
            startScreen.SetActive(false);
            rulesScreen.SetActive(true);

            rulesText.ForceMeshUpdate();
            rulesText.maxVisibleCharacters = 0;

            typingCoroutine = StartCoroutine(TypeText());
        }
        else if (rulesScreen.activeSelf)
        {
            if (isTyping)
            {
                if (typingCoroutine != null)
                    StopCoroutine(typingCoroutine);

                rulesText.maxVisibleCharacters =
                    rulesText.textInfo.characterCount;

                isTyping = false;
                typingCoroutine = null;
            }
            else
            {
                rulesScreen.SetActive(false);
                desktopScreen.SetActive(true);
                GameManager.instance.StartGame();
            }
        }
    }

    IEnumerator TypeText()
    {
        isTyping = true;
        rulesText.ForceMeshUpdate();

        int total = rulesText.textInfo.characterCount;

        for (int i = 0; i < total; i++)
        {
            rulesText.maxVisibleCharacters = i + 1;
            yield return new WaitForSeconds(typingSpeed);
        }

        isTyping = false;
        typingCoroutine = null;
    }
}

