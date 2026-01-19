using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Guard MDP System - Markov Decision Process for intelligent decision making
/// Predicts player movement and selects optimal chase strategies
/// </summary>
public class GuardMDP : MonoBehaviour
{
    private GuardAI ai;

    [Header("MDP Parameters")]
    [SerializeField] private float discountFactor = 0.9f;      // Future reward discount
    [SerializeField] private float predictionWeight = 0.7f;    // Puts weight in prediction vs current
    [SerializeField] private int predictionSamples = 8;        // Samples from history
    [SerializeField] private float predictionTime = 2.5f;      // Seconds ahead to predict

    [Header("Action Values")]
    [SerializeField] private float directChaseValue = 8f;
    [SerializeField] private float predictiveChaseValue = 12f;
    [SerializeField] private float interceptValue = 15f;

    // State tracking
    private Vector3 playerVelocity = Vector3.zero;
    private Vector3 lastPlayerPosition;
    private Vector3 predictedPosition;

    // MDP state values
    private Dictionary<string, float> stateValues = new Dictionary<string, float>();

    public void Initialize(GuardAI guardAI)
    {
        ai = guardAI;

        if (ai.Player != null)
            lastPlayerPosition = ai.Player.position;

        InitializeMDP();
    }

    void InitializeMDP()
    {
        // Initialize state-value mappings
        stateValues["Patrol"] = 0f;
        stateValues["Detect"] = 5f;
        stateValues["Chase"] = 10f;
        stateValues["Search"] = 3f;
        stateValues["Capture"] = 100f;
    }

    public void UpdatePredictions()
    {
        if (ai.Player == null) return;

        UpdatePlayerVelocity();
        predictedPosition = PredictPlayerPosition();
    }

    void UpdatePlayerVelocity()
    {
        Vector3 currentPos = ai.Player.position;
        playerVelocity = (currentPos - lastPlayerPosition) / Time.deltaTime;
        lastPlayerPosition = currentPos;

        // Smooth velocity to reduce jitter
        playerVelocity = Vector3.Lerp(playerVelocity, (currentPos - lastPlayerPosition) / Time.deltaTime, 0.3f);
    }

    public Vector3 PredictPlayerPosition()
    {
        if (ai.PlayerTracker == null)
        {
            // Simple physics-based prediction
            return ai.Player.position + playerVelocity * predictionTime;
        }

        // Advanced prediction using movement tracker
        List<Vector3> recentPositions = ai.PlayerTracker.GetRecentPositions(predictionSamples);

        if (recentPositions.Count < 2)
            return ai.Player.position;

        // Calculate average direction from history
        Vector3 avgDirection = Vector3.zero;
        for (int i = 1; i < recentPositions.Count; i++)
        {
            avgDirection += (recentPositions[i] - recentPositions[i - 1]);
        }
        avgDirection /= (recentPositions.Count - 1);

        // Combine current velocity with historical patterns
        Vector3 blendedVelocity = Vector3.Lerp(playerVelocity, avgDirection, predictionWeight);

        // Predict future position
        return ai.Player.position + blendedVelocity * predictionTime;
    }

    public Vector3 GetBestChaseTarget()
    {
        // Evaluate different chase strategies
        Vector3 currentTarget = ai.Player.position;
        Vector3 predictedTarget = predictedPosition;
        Vector3 interceptTarget = CalculateInterceptPoint();

        // Calculate action values
        float currentValue = CalculateActionValue(currentTarget, directChaseValue);
        float predictedValue = CalculateActionValue(predictedTarget, predictiveChaseValue);
        float interceptValue = CalculateActionValue(interceptTarget, this.interceptValue);

        // Select best action
        if (interceptValue > predictedValue && interceptValue > currentValue)
        {
            return interceptTarget;
        }
        else if (predictedValue > currentValue)
        {
            return predictedTarget;
        }
        else
        {
            return currentTarget;
        }
    }

    Vector3 CalculateInterceptPoint()
    {
        // Calculate where to intercept player based on relative speeds
        float guardSpeed = ai.Agent.speed;
        Vector3 toPlayer = ai.Player.position - transform.position;
        float distanceToPlayer = toPlayer.magnitude;

        // Estimate time to intercept
        float playerSpeed = playerVelocity.magnitude;
        if (playerSpeed < 0.1f)
            return predictedPosition; // Player stationary, use prediction

        // Calculate intercept time
        float interceptTime = distanceToPlayer / (guardSpeed + 0.1f);

        // Project player position at intercept time
        Vector3 interceptPoint = ai.Player.position + playerVelocity * interceptTime;

        return interceptPoint;
    }

    float CalculateActionValue(Vector3 targetPosition, float baseValue)
    {
        // Calculate expected value of moving to target position
        float distanceToTarget = Vector3.Distance(transform.position, targetPosition);
        float distanceFromTargetToPlayer = Vector3.Distance(targetPosition, ai.Player.position);

        // Value is higher when:
        // 1. Target is close to player
        // 2. Target is reachable
        // 3. We're not already far from player

        float proximityValue = baseValue / (1f + distanceFromTargetToPlayer);
        float costPenalty = distanceToTarget * 0.15f;

        float totalValue = proximityValue - costPenalty;

        // Apply discount factor
        totalValue *= discountFactor;

        return totalValue;
    }

    public float CalculateStateReward(GuardState state)
    {
        // We initalize our point system
        float reward = 0f;

        // Distance to lplr
        float distToPlayer = Vector3.Distance(transform.position, ai.Player.position);

        switch (state)
        {
            case GuardState.Patrol:
                reward = -0.1f; // Small penalty for patrolling
                break;
            case GuardState.Detect:
                reward = 5f; // This is good as we spotted lplr
                break;
            case GuardState.Chase:
                reward = 12f - distToPlayer * 0.8f; // We chase if up close, reward is greater
                break;
            case GuardState.Search:
                reward = 3f - distToPlayer * 0.3f; // Less reward
                break;
            case GuardState.Capture:
                reward = 100f; // Maximum reward
                break;
        }

        return reward;
    }

    public Vector3 GetPredictedPosition() => predictedPosition;
}