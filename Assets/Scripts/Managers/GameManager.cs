using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private GameObject gameOverScreen;
    [SerializeField] private GameObject winScreen;
    [SerializeField] private GameObject hudCanvas;

    [Header("Game Settings")]
    [SerializeField] private int totalDiamondsToCollect = 3;
    private int diamondsCollected = 0;

    [Header("Audio")]
    [SerializeField] private AudioClip gameOverSound;
    [SerializeField] private AudioClip winSound;

    private bool gameEnded = false;
    private AudioSource audioSource;

    // singleton instance for easy access from other scripts
    public static GameManager Instance { get; private set; }

    void Awake()
    {
        // implement singleton pattern
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject); // persist across scenes
        }
        else
        {
            Destroy(gameObject);
            return;
        }
    }

    void Start()
    {
        // get or add audio source
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
        }

        // hide end screens at game start
        if (gameOverScreen != null)
            gameOverScreen.SetActive(false);

        if (winScreen != null)
            winScreen.SetActive(false);
    }

    public void CollectDiamond()
    {
        // ignore if game already ended
        if (gameEnded) return;

        // increment diamond counter
        diamondsCollected++;
        Debug.Log($"Diamond collected! Total: {diamondsCollected}/{totalDiamondsToCollect}");

        // check if player collected all diamonds
        if (diamondsCollected >= totalDiamondsToCollect)
        {
            Win();
        }
    }

    public void GameOver()
    {
        // prevent multiple game over triggers
        if (gameEnded) return;

        gameEnded = true;
        Debug.Log("Game Over!");

        // play game over sound
        if (gameOverSound != null && audioSource != null)
        {
            audioSource.PlayOneShot(gameOverSound);
        }

        // show game over screen after delay
        StartCoroutine(ShowGameOverScreen());
    }

    IEnumerator ShowGameOverScreen()
    {
        // small delay for dramatic effect
        yield return new WaitForSeconds(1.5f);

        // hide hud
        if (hudCanvas != null)
            hudCanvas.SetActive(false);

        // show game over screen
        if (gameOverScreen != null)
            gameOverScreen.SetActive(true);

        // unlock and show cursor for ui interaction
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void Win()
    {
        // prevent multiple win triggers
        if (gameEnded) return;

        gameEnded = true;
        Debug.Log("You Win!");

        // play win sound
        if (winSound != null && audioSource != null)
        {
            audioSource.PlayOneShot(winSound);
        }

        // show win screen after delay
        StartCoroutine(ShowWinScreen());
    }

    IEnumerator ShowWinScreen()
    {
        // small delay before showing win screen
        yield return new WaitForSeconds(1f);

        // hide hud
        if (hudCanvas != null)
            hudCanvas.SetActive(false);

        // show win screen
        if (winScreen != null)
            winScreen.SetActive(true);

        // unlock and show cursor for ui interaction
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    // ui button functions
    public void RestartGame()
    {
        // reset game state
        gameEnded = false;
        diamondsCollected = 0;

        // reload current scene
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void LoadMainMenu()
    {
        // load main menu scene (scene index 0 or by name)
        SceneManager.LoadScene(0);
    }

    public void QuitGame()
    {
        Debug.Log("Quitting game...");
        Application.Quit();

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    // public getters for other scripts
    public int GetDiamondsCollected() => diamondsCollected;
    public int GetTotalDiamonds() => totalDiamondsToCollect;
    public bool IsGameEnded() => gameEnded;
}