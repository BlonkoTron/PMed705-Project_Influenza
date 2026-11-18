using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class StartScreenController : MonoBehaviour
{
    public GameObject startScreen;
    public GameObject rulesScreen;

    [Header("VoiceLines")]
    [SerializeField] private AudioClip IntroVoiceLine;

    [Header("Registration")]
    [SerializeField] private GameObject registrationScreen;
    [SerializeField] private Button registrationButton;

    [Header("Registration Input Fields")]
    [SerializeField] private TMP_InputField nameInput;
    [SerializeField] private TMP_InputField surnameInput;
    [SerializeField] private TMP_InputField addressInput;
    [SerializeField] private TMP_InputField dayInput;
    [SerializeField] private TMP_InputField monthInput;
    [SerializeField] private TMP_InputField yearInput;

    [Header("Registration Error Message")]
    [SerializeField] private TMP_Text registrationErrorMessage;

    [Header("Terms and Conditions")]
    [SerializeField] private GameObject termsScreen;
    [SerializeField] private Button acceptButton;

    public GameObject desktopScreen;
    public TMP_Text rulesText;

    public float typingSpeed = 0.04f;

    private bool isTyping;
    private Coroutine typingCoroutine;

    void Start()
    {
        startScreen.SetActive(true);
        rulesScreen.SetActive(false);
        registrationScreen.SetActive(false);
        termsScreen.SetActive(false);
        desktopScreen.SetActive(false);

        // Hide error message initially
        registrationErrorMessage.gameObject.SetActive(false);

        // Connect buttons automatically
        registrationButton.onClick.AddListener(GoToTerms);
        acceptButton.onClick.AddListener(AcceptTerms);
    }

    void OnDestroy()
    {
        if (registrationButton != null)
            registrationButton.onClick.RemoveListener(GoToTerms);

        if (acceptButton != null)
            acceptButton.onClick.RemoveListener(AcceptTerms);
    }

    void Update()
    {
        if (!Input.GetKeyDown(KeyCode.Return) &&
            !Input.GetKeyDown(KeyCode.KeypadEnter))
            return;

        // StartScreen -> RulesScreen
        if (startScreen.activeSelf)
        {
            startScreen.SetActive(false);
            rulesScreen.SetActive(true);

            SoundManager.Instance.PlaySound2D(IntroVoiceLine);

            rulesText.ForceMeshUpdate();
            rulesText.maxVisibleCharacters = 0;

            typingCoroutine = StartCoroutine(TypeText());
        }

        // RulesScreen -> RegistrationScreen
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
                SoundManager.Instance.StopPlaying();
                rulesScreen.SetActive(false);
                registrationScreen.SetActive(true);

            }
        }

        // Enter does nothing on RegistrationScreen or TermsScreen
    }

    public void GoToTerms()
    {
        if (!registrationScreen.activeSelf)
            return;

        // Check if all registration fields are filled
        bool allFieldsFilled =
            !string.IsNullOrWhiteSpace(nameInput.text) &&
            !string.IsNullOrWhiteSpace(surnameInput.text) &&
            !string.IsNullOrWhiteSpace(addressInput.text) &&
            !string.IsNullOrWhiteSpace(dayInput.text) &&
            !string.IsNullOrWhiteSpace(monthInput.text) &&
            !string.IsNullOrWhiteSpace(yearInput.text);

        // If any field is empty, show an error message
        if (!allFieldsFilled)
        {
            registrationErrorMessage.text =
                "Please fill in all the fields before continuing.";

            registrationErrorMessage.gameObject.SetActive(true);

            return;
        }

        // All fields are filled: hide error and continue
        registrationErrorMessage.gameObject.SetActive(false);

        ChatManager.instance.playerName = nameInput.text;

        GameManager.instance.CreateEntry($"{nameInput.text} {surnameInput.text}","Name");
        GameManager.instance.CreateEntry($"{dayInput.text}/{monthInput.text}/{yearInput.text}","Birthday");

        registrationScreen.SetActive(false);
        termsScreen.SetActive(true);
    }

    public void AcceptTerms()
    {
        if (!termsScreen.activeSelf)
            return;

        termsScreen.SetActive(false);
        desktopScreen.SetActive(true);

        GameManager.instance.StartGame();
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
