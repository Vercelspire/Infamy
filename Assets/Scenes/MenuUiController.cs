using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public class MenuUIController : MonoBehaviour
{
    public GameObject instructionsPanel;
    public string gameSceneName;

    public void OpenInstructions()
    {
        instructionsPanel.SetActive(true);
    }

    public void CloseInstructions()
    {
        instructionsPanel.SetActive(false);
    }

    public void PlayGame()
    {
        Debug.Log("Button Clicked");
        SceneManager.LoadScene(gameSceneName);
    }
}