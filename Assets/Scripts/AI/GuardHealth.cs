using System.Collections;
using UnityEngine;

/// <summary>
/// Guard Health System - Handles damage, death, and visual feedback
/// Properly integrates with rock projectiles and collision system
/// </summary>
public class GuardHealth : MonoBehaviour
{
    [Header("Health Settings")]
    [SerializeField] private int maxHealth = 4;
    private int currentHealth;

    [Header("Audio")]
    [SerializeField] private AudioClip hitSound;
    [SerializeField] private AudioClip deathSound;

    private AudioSource audioSource;
    private Renderer guardRenderer;
    private Color originalColor;
    private bool isDead = false;

    void Start()
    {
        currentHealth = maxHealth;

        // Get or add audio source
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
        }

        // Get renderer for visual feedback
        guardRenderer = GetComponent<Renderer>();
        if (guardRenderer != null)
        {
            originalColor = guardRenderer.material.color;
        }

        Debug.Log($"{gameObject.name}: Guard health initialized ({currentHealth}/{maxHealth})");
    }

    // Called by rock projectiles
    public void TakeDamage(int damage)
    {
        if (isDead) return;

        currentHealth -= damage;
        currentHealth = Mathf.Max(currentHealth, 0);

        Debug.Log($"{gameObject.name}: Took {damage} damage! Health: {currentHealth}/{maxHealth}");

        // Play hit sound
        if (hitSound != null && audioSource != null)
        {
            audioSource.PlayOneShot(hitSound);
        }

        // Visual feedback
        StartCoroutine(DamageFlash());

        // Check for death
        if (currentHealth <= 0)
        {
            Die();
        }
    }

    IEnumerator DamageFlash()
    {
        if (guardRenderer == null) yield break;

        // Flash red briefly
        Color flashColor = Color.red;
        guardRenderer.material.color = flashColor;

        yield return new WaitForSeconds(0.15f);

        guardRenderer.material.color = originalColor;
    }

    void Die()
    {
        if (isDead) return;
        isDead = true;

        // We know Guard is Defeated
        Debug.Log($"{gameObject.name}: Guard defeated!");

        // Play death sound
        if (deathSound != null && audioSource != null)
        {
            audioSource.PlayOneShot(deathSound);
        }

        // Disable AI components
        GuardAI ai = GetComponent<GuardAI>();
        if (ai != null)
        {
            ai.enabled = false;
        }

        // Disable all AI subsystems
        GuardStateMachine stateMachine = GetComponent<GuardStateMachine>();
        GuardDetection detection = GetComponent<GuardDetection>();
        GuardMovement movement = GetComponent<GuardMovement>();
        GuardMDP mdp = GetComponent<GuardMDP>();

        if (stateMachine != null) stateMachine.enabled = false;
        if (detection != null) detection.enabled = false;
        if (movement != null) movement.enabled = false;
        if (mdp != null) mdp.enabled = false;

        // Disable NavMeshAgent
        UnityEngine.AI.NavMeshAgent agent = GetComponent<UnityEngine.AI.NavMeshAgent>();
        if (agent != null)
        {
            agent.enabled = false;
        }

        // Disable collider to prevent further interactions
        Collider col = GetComponent<Collider>();
        if (col != null)
        {
            col.enabled = false;
        }

        // Play death animation
        StartCoroutine(DeathAnimation());
    }

    IEnumerator DeathAnimation()
    {
        float duration = 1.5f;
        float elapsed = 0f;
        Vector3 startScale = transform.localScale;
        Vector3 startPos = transform.position;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;

            // Shrink and sink into ground
            transform.localScale = Vector3.Lerp(startScale, Vector3.zero, t);
            transform.position = Vector3.Lerp(startPos, startPos - Vector3.up * 0.5f, t);

            // Fade out if possible
            if (guardRenderer != null)
            {
                Color color = guardRenderer.material.color;
                color.a = 1f - t;
                guardRenderer.material.color = color;
            }

            yield return null;
        }

        // Destroy after animation
        Destroy(gameObject);
    }

    // Public getters
    public bool IsDead() => isDead;
    public int GetCurrentHealth() => currentHealth;
    public int GetMaxHealth() => maxHealth;
}