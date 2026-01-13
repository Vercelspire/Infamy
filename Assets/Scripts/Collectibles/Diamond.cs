using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Diamond : MonoBehaviour
{
    [Header("Visual Settings")]
    [SerializeField] private float rotationSpeed = 100f;
    [SerializeField] private float bobSpeed = 1.5f;
    [SerializeField] private float bobHeight = 0.2f;
    [SerializeField] private bool createVisualOnStart = true;

    [Header("Audio")]
    [SerializeField] private AudioClip collectSound;

    [Header("Effects")]
    [SerializeField] private GameObject collectEffect;

    [Header("Pickup Mode")]
    [SerializeField] private bool requireManualPickup = false; // if true, need to press key

    private Vector3 startPosition;
    private AudioSource audioSource;

    void Start()
    {
        startPosition = transform.position;

        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
        }

        if (createVisualOnStart)
        {
            CreateDiamondVisual();
        }
    }

    void CreateDiamondVisual()
    {
        DiamondVisual visual = gameObject.AddComponent<DiamondVisual>();
    }

    void Update()
    {
        transform.Rotate(Vector3.up, rotationSpeed * Time.deltaTime);

        float newY = startPosition.y + Mathf.Sin(Time.time * bobSpeed) * bobHeight;
        transform.position = new Vector3(transform.position.x, newY, transform.position.z);
    }

    void OnTriggerEnter(Collider other)
    {
        // only auto-collect if manual pickup is disabled
        if (!requireManualPickup && other.CompareTag("Player"))
        {
            CollectDiamond();
        }
    }

    void CollectDiamond()
    {
        Debug.Log("Diamond collected!");

        if (collectSound != null && audioSource != null)
        {
            AudioSource.PlayClipAtPoint(collectSound, transform.position);
        }

        if (collectEffect != null)
        {
            Instantiate(collectEffect, transform.position, Quaternion.identity);
        }

        GameManager gameManager = GameManager.Instance;
        if (gameManager != null)
        {
            gameManager.CollectDiamond();
        }
        else
        {
            Debug.LogError("GameManager not found!");
        }

        Destroy(gameObject);
    }
}