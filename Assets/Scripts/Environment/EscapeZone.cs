using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EscapeZone : MonoBehaviour
{
    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            // check if player has collected all diamonds
            DiamondSpawner diamondSpawner = FindObjectOfType<DiamondSpawner>();

            if (diamondSpawner != null && diamondSpawner.CanEscape())
            {
                // player wins!
                GameManager gameManager = GameManager.Instance;
                if (gameManager != null)
                {
                    gameManager.Win();
                }
            }
            else
            {
                Debug.Log("You need to fill your bag with diamonds before escaping!");
            }
        }
    }
}