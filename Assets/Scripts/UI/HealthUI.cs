using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// displays player health as heart icons in the UI
public class HealthUI : MonoBehaviour
{
    [Header("Heart Settings")]
    [SerializeField] private GameObject heartPrefab; // UI Image prefab for heart icon
    [SerializeField] private Transform heartsContainer; // parent transform to hold hearts

    [Header("References")]
    [SerializeField] private PlayerHealth playerHealth; // reference to player health script

    private List<GameObject> heartIcons = new List<GameObject>(); // list of spawned heart UI objects

    void Start()
    {
        // find player health if not assigned
        if (playerHealth == null)
        {
            playerHealth = FindObjectOfType<PlayerHealth>();
        }

        // subscribe to health change event
        if (playerHealth != null)
        {
            playerHealth.OnHealthChanged += UpdateHearts;
            UpdateHearts(); // initialize hearts on start
        }
        else
        {
            Debug.LogError("HealthUI: PlayerHealth not found!");
        }
    }

    // updates heart display based on current health
    void UpdateHearts()
    {
        if (playerHealth == null || heartsContainer == null || heartPrefab == null) return;

        // get current and max health
        int currentHealth = playerHealth.GetCurrentHealth();
        int maxHealth = playerHealth.GetMaxHealth();

        // clear existing hearts
        foreach (GameObject heart in heartIcons)
        {
            Destroy(heart);
        }
        heartIcons.Clear();

        // create heart icons
        for (int i = 0; i < maxHealth; i++)
        {
            // instantiate heart as child of container
            GameObject heart = Instantiate(heartPrefab, heartsContainer);

            // get image component
            Image heartImage = heart.GetComponent<Image>();
            if (heartImage != null)
            {
                // filled hearts for active health, greyed out for lost health
                if (i < currentHealth)
                {
                    heartImage.color = Color.red; // red for filled hearts
                }
                else
                {
                    heartImage.color = new Color(0.3f, 0.3f, 0.3f, 0.5f); // grey for empty hearts
                }
            }

            heartIcons.Add(heart);
        }
    }

    void OnDestroy()
    {
        // unsubscribe from events to prevent memory leaks
        if (playerHealth != null)
        {
            playerHealth.OnHealthChanged -= UpdateHearts;
        }
    }
}