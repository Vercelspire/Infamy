using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerHealth : MonoBehaviour
{
    [Header("Health Settings")]
    [SerializeField] private int maxHealth = 5;
    private int currentHealth;

    [Header("Damage Settings")]
    [SerializeField] private float invincibilityDuration = 1f;
    private bool isInvincible = false;

    [Header("Audio")]
    [SerializeField] private AudioClip damageSound;
    [SerializeField] private AudioClip deathSound;
    private AudioSource audioSource;

    [Header("Visual Feedback")]
    private Renderer playerRenderer;
    private Color originalColor;

    private bool isDead = false;

    // event for UI updates
    public event Action OnHealthChanged;

    void Start()
    {
        // set current health to max at start
        currentHealth = maxHealth;

        // ig like roblox remote
        OnHealthChanged?.Invoke();

        // get or add audio source component
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
        }

        // get player renderer for visual feedback
        playerRenderer = GetComponentInChildren<Renderer>();
        if (playerRenderer != null)
        {
            // store original material color
            originalColor = playerRenderer.material.color;
        }

        Debug.Log($"Player started with {currentHealth}/{maxHealth} health");
    }

    // called when player collides with something
    void OnCollisionEnter(Collision collision)
    {
        // check if player collided with a guard
        if (collision.gameObject.CompareTag("Guard"))
        {
            // try to damage the player
            TakeDamage(1);
        }
    }

    // called when player enters a trigger collider
    void OnTriggerEnter(Collider other)
    {
        // check if player entered a guard's trigger zone
        if (other.gameObject.CompareTag("Guard"))
        {
            // try to damage the player
            TakeDamage(1);
        }
    }

    // handles player taking damage
    public void TakeDamage(int damage)
    {
        // if player is dead or invincible, don't take damage
        if (isDead || isInvincible) return;

        // reduce health by damage amount
        currentHealth -= damage;
        // make sure health doesn't go below 0
        currentHealth = Mathf.Max(currentHealth, 0);

        Debug.Log($"Player took {damage} damage! Health: {currentHealth}/{maxHealth}");

        OnHealthChanged?.Invoke();
        // play damage sound
        if (damageSound != null && audioSource != null)
        {
            audioSource.PlayOneShot(damageSound);
        }

        // start visual damage feedback
        StartCoroutine(DamageFlash());

        // start invincibility frames
        StartCoroutine(InvincibilityFrames());

        // check if player died - ONLY freeze if health is 0
        if (currentHealth <= 0)
        {
            Die();
        }
    }

    // makes player invincible for a short duration
    IEnumerator InvincibilityFrames()
    {
        // set invincible flag
        isInvincible = true;

        // wait for invincibility duration
        yield return new WaitForSeconds(invincibilityDuration);

        // remove invincibility
        isInvincible = false;
    }

    // visual feedback when player takes damage
    IEnumerator DamageFlash()
    {
        if (playerRenderer == null) yield break;

        // flash between red and original color
        int flashes = 3;
        float flashDuration = invincibilityDuration / (flashes * 2);

        for (int i = 0; i < flashes; i++)
        {
            // change to red
            playerRenderer.material.color = Color.red;
            yield return new WaitForSeconds(flashDuration);

            // change back to original color
            playerRenderer.material.color = originalColor;
            yield return new WaitForSeconds(flashDuration);
        }

        // ensure color is back to original
        playerRenderer.material.color = originalColor;
    }

    // handles player death
    void Die()
    {
        // if already dead, don't run again
        if (isDead) return;

        // set dead flag
        isDead = true;

        Debug.Log("Player has died!");

        // play death sound
        if (deathSound != null && audioSource != null)
        {
            audioSource.PlayOneShot(deathSound);
        }

        // freeze player movement
        PlayerMovement movement = GetComponent<PlayerMovement>();
        if (movement != null)
        {
            movement.FreezePlayer();
        }

        // trigger game over after a short delay
        StartCoroutine(TriggerGameOver());
    }

    // triggers game over after player death
    IEnumerator TriggerGameOver()
    {
        // wait 1 second before game over
        yield return new WaitForSeconds(1f);

        // try to find and notify game manager if it exists
        GameManager gameManager = FindObjectOfType<GameManager>();
        if (gameManager != null)
        {
            // check if GameManager has the method before calling
            if (gameManager.GetType().GetMethod("GameOver") != null)
            {
                gameManager.GameOver();
            }
        }
        else
        {
            // if no game manager exists, just log the death
            Debug.Log("GAME OVER - Player died!");
            // you could also reload the scene here:
            // UnityEngine.SceneManagement.SceneManager.LoadScene(
            //     UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
        }
    }

    // heals the player by specified amount
    public void Heal(int amount)
    {
        // if player is dead, can't heal
        if (isDead) return;

        // increase health
        currentHealth += amount;
        // cap health at max
        currentHealth = Mathf.Min(currentHealth, maxHealth);

        OnHealthChanged?.Invoke();
    }

    // public getters for UI and other systems
    public int GetCurrentHealth() => currentHealth;
    public int GetMaxHealth() => maxHealth;
    public bool IsDead() => isDead;
    public bool IsInvincible() => isInvincible;
}