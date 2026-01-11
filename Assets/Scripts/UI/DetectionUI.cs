using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class DetectionUI : MonoBehaviour
{
    [Header("UI Elements")]
    [SerializeField] private Image detectionIcon;
    [SerializeField] private Text detectionText;

    [Header("Detection States")]
    [SerializeField] private Color hiddenColor = Color.green;
    [SerializeField] private Color detectedColor = Color.yellow;
    [SerializeField] private Color chasingColor = Color.red;

    [Header("References")]
    [SerializeField] private GuardAI[] guards; // assign all guards in scene

    private bool isDetected = false;
    private bool isBeingChased = false;

    void Start()
    {
    }

    void Update()
    {
    }
}