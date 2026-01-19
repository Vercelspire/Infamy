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
    private Vector3 startPosition;
    private AudioSource audioSource;

    void Start()
    {
        startPosition = transform.position;
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
            audioSource = gameObject.AddComponent<AudioSource>();
        if (createVisualOnStart)
            CreateDiamondVisual();
        Collider col = GetComponent<Collider>();
        if (col == null)
        {
            SphereCollider sphereCol = gameObject.AddComponent<SphereCollider>();
            sphereCol.isTrigger = true;
            sphereCol.radius = 1.0f;
        }
        else
        {
            col.isTrigger = true;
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

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player"))
            return;
        CollectDiamond();
    }

    private void CollectDiamond()
    {
        if (collectSound != null)
            AudioSource.PlayClipAtPoint(collectSound, transform.position);
        if (collectEffect != null)
            Instantiate(collectEffect, transform.position, Quaternion.identity);
        if (GameManager.Instance != null)
        {
            GameManager.Instance.CollectDiamond();
        }
        Destroy(gameObject);
    }
}