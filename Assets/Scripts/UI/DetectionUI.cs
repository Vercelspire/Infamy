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
        // find all guards if not assigned in inspector
        if (guards == null || guards.Length == 0)
        {
            guards = FindObjectsOfType<GuardAI>();
        }

        UpdateUI();
    }

    void Update()
    {
        // check detection status every frame
        CheckDetectionStatus();
        UpdateUI();
    }

    void CheckDetectionStatus()
    {
        // reset detection flags
        isDetected = false;
        isBeingChased = false;

        // check all guards in the scene
        foreach (GuardAI guard in guards)
        {
            if (guard == null) continue;

            // get current guard state
            GuardAI.GuardState state = guard.GetCurrentState();

            // check if being chased or captured
            if (state == GuardAI.GuardState.Chase || state == GuardAI.GuardState.Capture)
            {
                isBeingChased = true;
                isDetected = true;
                break; // no need to check other guards
            }
            // check if detected but not yet chasing
            else if (state == GuardAI.GuardState.Detect || guard.HasLineOfSight())
            {
                isDetected = true;
            }
        }
    }

    void UpdateUI()
    {
        // update detection icon color
        if (detectionIcon != null)
        {
            if (isBeingChased)
            {
                detectionIcon.color = chasingColor; // red when being chased
            }
            else if (isDetected)
            {
                detectionIcon.color = detectedColor; // yellow when spotted
            }
            else
            {
                detectionIcon.color = hiddenColor; // green when hidden
            }
        }

        // update detection text
        if (detectionText != null)
        {
            if (isBeingChased)
            {
                detectionText.text = "ALERT: CHASED!";
                detectionText.color = chasingColor;
            }
            else if (isDetected)
            {
                detectionText.text = "CAUTION: SPOTTED!";
                detectionText.color = detectedColor;
            }
            else
            {
                detectionText.text = "HIDDEN";
                detectionText.color = hiddenColor;
            }
        }
    }
}