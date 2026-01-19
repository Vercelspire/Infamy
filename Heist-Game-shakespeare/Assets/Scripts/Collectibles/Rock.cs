using System.Collections;
using System.Collections.Generic;
using UnityEngine;


// skidded + pasted from Diamond
public class Rock : MonoBehaviour
{
    [Header("Visual Settings")]
    [SerializeField] private float rotationSpeed = 50f;
    [SerializeField] private float bobSpeed = 1f;
    [SerializeField] private float bobHeight = 0.1f;

    [Header("Audio")]
    [SerializeField] private AudioClip pickupSound;

    private Vector3 startPosition;
    private AudioSource audioSource;

    void Start()
    {
        startPosition = transform.position;
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
            audioSource = gameObject.AddComponent<AudioSource>();

        Collider col = GetComponent<Collider>();
        if (col == null)
        {
            SphereCollider sphereCol = gameObject.AddComponent<SphereCollider>();
            sphereCol.isTrigger = true;
            sphereCol.radius = 2.0f; // large pickup radius
        }
        else
        {
            col.isTrigger = true;
        }

        // must have rock tag
        gameObject.tag = "Rock";
    }

    void Update()
    {
        // rotate
        transform.Rotate(Vector3.up, rotationSpeed * Time.deltaTime);

        // bob up and down
        float newY = startPosition.y + Mathf.Sin(Time.time * bobSpeed) * bobHeight;
        transform.position = new Vector3(transform.position.x, newY, transform.position.z);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player"))
            return;

        PickupRock();
    }

    private void PickupRock()
    {
        Debug.Log("Rock picked up!");

        // play sound
        if (pickupSound != null)
            AudioSource.PlayClipAtPoint(pickupSound, transform.position);

        // tell GameManagers like diamond
        if (GameManager.Instance != null)
        {
            GameManager.Instance.CollectRock();
        }
        else
        {
            Debug.LogError("GameManager.Instance not found!");
        }

        // Destroy the rock
        Destroy(gameObject);
    }
}