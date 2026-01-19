using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    // -------------------- Singleton ---------------------------
    public static GameManager Instance { get; private set; }

    // -------------------- UI References -----------------------
    [Header("UI References")]
    [SerializeField] private GameObject gameOverScreen;
    [SerializeField] private GameObject winScreen;
    [SerializeField] private GameObject hudCanvas;

    // -------------------- Audio -------------------------------
    [Header("Audio")]
    [SerializeField] private AudioClip gameOverSound;
    [SerializeField] private AudioClip winSound;
    private AudioSource audioSource;

    // -------------------- Diamond Tracking --------------------
    [Header("Diamond Settings")]
    [SerializeField] private int maxDiamonds = 7;
    private int diamondsCollected = 0;
    private int diamondsHeld = 0;

    // -------------------- Rock Tracking -----------------------
    [Header("Rock Settings")]  
    [SerializeField] private int maxRocks = 7;
    private int rocksCollected = 0;  // Total rocks collected
    private int rocksHeld = 0;        // Rocks currently available to throw

    // -------------------- Game State --------------------------
    private bool gameEnded = false;

    // -------------------- Events ------------------------------
    public static event System.Action OnDiamondCountChanged;
    public static event System.Action OnRockCountChanged;

    void Awake()
    {
        Debug.Log("========== GameManager Awake START ==========");

        // Singleton setup
        if (Instance == null)
        {
            Instance = this;
            Debug.Log("GameManager: Instance set successfully!");
        }
        else
        {
            Debug.LogWarning("GameManager: Duplicate instance detected, destroying this one");
            Destroy(gameObject);
            return;
        }

        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
            audioSource = gameObject.AddComponent<AudioSource>();

        Debug.Log("========== GameManager Awake END ==========");
    }

    void Start()
    {
        Debug.Log("========== GameManager Start BEGIN ==========");

        diamondsCollected = 0;
        rocksCollected = 0; 
        rocksHeld = 0;
        gameEnded = false;

        if (gameOverScreen != null) gameOverScreen.SetActive(false);
        if (winScreen != null) winScreen.SetActive(false);
        if (hudCanvas != null) hudCanvas.SetActive(true);

        Debug.Log("GameManager: Invoking events from Start()");
        OnDiamondCountChanged?.Invoke();
        OnRockCountChanged?.Invoke();

        Debug.Log("========== GameManager Start END ==========");
    }

    // -------------------- Diamond Collection ------------------
    public void CollectDiamond()
    {
        Debug.Log("$$$$$ GameManager.CollectDiamond() CALLED $$$$$");

        if (gameEnded)
        {
            Debug.Log("Game already ended, ignoring diamond collection");
            return;
        }

        diamondsCollected++;
        diamondsHeld++;
        Debug.Log($"***** Diamond collected: {diamondsCollected}/{maxDiamonds} *****");

        Debug.Log("About to invoke OnDiamondCountChanged event...");
        OnDiamondCountChanged?.Invoke();
        Debug.Log("OnDiamondCountChanged event invoked!");
    }

    // -------------------- Rock Collection ---------------------
    public void CollectRock()
    {
        Debug.Log("$$$$$ GameManager.CollectRock() CALLED $$$$$");

        if (gameEnded)
        {
            Debug.Log("Game already ended, ignoring rock collection");
            return;
        }

        rocksCollected++;
        rocksHeld++;  // increment rocksHeld!
        Debug.Log($"***** Rock collected: {rocksCollected}/{maxRocks}, Held: {rocksHeld} *****");

        Debug.Log("About to invoke OnRockCountChanged event...");
        OnRockCountChanged?.Invoke();
        Debug.Log("OnRockCountChanged event invoked!");
    }

    // -------------------- Rock Usage --------------------------
    public void UseRock()
    {
        if (gameEnded || rocksHeld <= 0) return;

        rocksHeld--;
        rocksCollected--;  // Also decrement collected for UI
        Debug.Log($"***** Rock used! Remaining held: {rocksHeld}, Remaining collected: {rocksCollected} *****");

        OnRockCountChanged?.Invoke();
    }

    // -------------------- Public Getters ----------------------
    public int GetDiamondsCollected() => diamondsCollected;
    public int GetMaxDiamonds() => maxDiamonds;

    public int GetRocksHeld() => rocksHeld;
    public int GetRockCollected() => rocksCollected;
    public int GetMaxRock() => maxRocks;
    public bool CanEscape() => diamondsCollected >= maxDiamonds;
    public bool IsGameEnded() => gameEnded;

    // -------------------- Game Over ---------------------------
    public void GameOver()
    {
        if (gameEnded) return;
        gameEnded = true;
        if (gameOverSound != null)
            audioSource.PlayOneShot(gameOverSound);
        StartCoroutine(LoadSceneAfterDelay("GameOver", 1.5f));
    }

    // -------------------- Win ---------------------------------
    public void Win()
    {
        if (gameEnded) return;
        gameEnded = true;
        if (winSound != null)
            audioSource.PlayOneShot(winSound);
        StartCoroutine(LoadSceneAfterDelay("WinScreen", 1f));
    }

    IEnumerator LoadSceneAfterDelay(string sceneName, float delay)
    {
        yield return new WaitForSeconds(delay);
        SceneManager.LoadScene(sceneName);
    }

    // -------------------- UI Buttons --------------------------
    public void RestartGame()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void LoadMainMenu() => SceneManager.LoadScene(0);
    public void LoadGameScene() => SceneManager.LoadScene("GameScene");

    public void QuitGame()
    {
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}