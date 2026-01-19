using UnityEngine;
using TMPro;

// this is aids debugging ik, I got mad lazy

// forgot to create a empty game object to attach my stupid game manager
public class DiamondIconCounterUI : MonoBehaviour
{

    // ahh text
    [SerializeField] private TextMeshProUGUI diamondText;

    void Awake()
    {
        Debug.Log("########## IconCounterUI Awake ##########");
        Debug.Log("IconCounterUI: diamondText assigned = " + (diamondText != null));
        if (diamondText != null)
        {
            Debug.Log("IconCounterUI: diamondText.text = '" + diamondText.text + "'");
        }
    }

    void Start()
    {
        Debug.Log("########## IconCounterUI Start ##########");
        Debug.Log("IconCounterUI: About to subscribe to GameManager.OnDiamondCountChanged");

        GameManager.OnDiamondCountChanged += UpdateUI;

        Debug.Log("IconCounterUI: Subscribed! Now calling UpdateUI() for first time...");
        UpdateUI();
    }

    void OnDestroy()
    {
        Debug.Log("########## IconCounterUI OnDestroy ##########");
        GameManager.OnDiamondCountChanged -= UpdateUI;
    }

    void UpdateUI()
    {
        Debug.Log(">>>>>>>>>> UpdateUI() CALLED <<<<<<<<<<");

        if (diamondText == null)
        {
            Debug.LogError("ERROR: diamondText is NULL! You need to assign the TextMeshProUGUI component in the Inspector!");
            return;
        }

        if (GameManager.Instance == null)
        {
            Debug.LogError("ERROR: GameManager.Instance is NULL! GameManager doesn't exist in the scene!");
            return;
        }

        // read GameManager script about the diamonds
        int collected = GameManager.Instance.GetDiamondsCollected();

        // max diamonds is the setting we did for Diamonds prefab
        int max = GameManager.Instance.GetMaxDiamonds();

        string newText = $"x {collected}/{max}";

        Debug.Log($">>>>>> SETTING TEXT TO: '{newText}' <<<<<<");

        diamondText.text = newText;

        Debug.Log($">>>>>> TEXT NOW READS: '{diamondText.text}' <<<<<<");
    }
}