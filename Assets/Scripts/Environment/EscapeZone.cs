using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class EscapeZone : MonoBehaviour
{
    void Start()
    {
        BoxCollider col = GetComponent<BoxCollider>();
        col.isTrigger = true;
    }

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player"))
            return;

        GameManager gm = GameManager.Instance;
        if (gm == null)
        {
            Debug.LogError("GameManager not found!");
            return;
        }

        // Check if player has enough diamonds
        if (gm.CanEscape())
        {
            Debug.Log("Player escaped with all diamonds! LOADING WIN SCENE");
            gm.Win(); // This will load the Win scene
        }
        else
        {
            Debug.Log("Player tried to escape without enough diamonds! LOADING GAME OVER SCENE");
            gm.GameOver(); // This will load the Game Over scene
        }
    }
}