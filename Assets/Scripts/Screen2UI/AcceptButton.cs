
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class TermsAcceptance : MonoBehaviour
{
    public Button acceptButton;
    public Button declineButton;

    public string nextSceneName = "MainGame";

    void Start()
    {
        acceptButton.onClick.AddListener(AcceptTerms);
        declineButton.onClick.AddListener(DeclineTerms);
    }

    void AcceptTerms()
    {
        // Continue to the game
        SceneManager.LoadScene(nextSceneName);
    }

    void DeclineTerms()
    {
        // Player cannot continue
        Application.Quit();

        // Works in the Unity Editor for testing
        Debug.Log("Terms declined. Game cannot continue.");
    }
}
