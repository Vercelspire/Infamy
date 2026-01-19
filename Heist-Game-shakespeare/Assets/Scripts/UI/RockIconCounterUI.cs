using UnityEngine;
using TMPro;

// this is aids debugging ik, I got mad lazy

// forgot to create a empty game object to attach my stupid game manager
public class RockIconCounterUI : MonoBehaviour
{

    // ahh text
    [SerializeField] private TextMeshProUGUI rockText;

    void Awake()
    {
        Debug.Log("########## IconCounterUI Awake ##########");
        Debug.Log("IconCounterUI: rockText assigned = " + (rockText != null));
        if (rockText != null)
        {
            Debug.Log("IconCounterUI: rockText.text = '" + rockText.text + "'");
        }
    }

    void Start()
    {
        Debug.Log("########## IconCounterUI Start ##########");
        Debug.Log("IconCounterUI: About to subscribe to GameManager.OnRockCountChanged");

        GameManager.OnRockCountChanged += UpdateUI;

        Debug.Log("IconCounterUI: Subscribed! Now calling UpdateUI() for first time...");
        UpdateUI();
    }

    void OnDestroy()
    {
        Debug.Log("########## IconCounterUI OnDestroy ##########");
        GameManager.OnRockCountChanged -= UpdateUI;
    }

    void UpdateUI()
    {
        Debug.Log(">>>>>>>>>> UpdateUI() CALLED <<<<<<<<<<");

        if (rockText == null)
        {
            Debug.LogError("ERROR: rockText is NULL! You need to assign the TextMeshProUGUI component in the Inspector!");
            return;
        }

        if (GameManager.Instance == null)
        {
            Debug.LogError("ERROR: GameManager.Instance is NULL! GameManager doesn't exist in the scene!");
            return;
        }

        // read GameManager script about the rocks
        int collected = GameManager.Instance.GetRockCollected();

        // max rocks is the setting we did for Rocks prefab
        int max = GameManager.Instance.GetMaxRock();

        string newText = $"x {collected}/{max}";

        Debug.Log($">>>>>> SETTING TEXT TO: '{newText}' <<<<<<");

        rockText.text = newText;

        Debug.Log($">>>>>> TEXT NOW READS: '{rockText.text}' <<<<<<");
    }
}