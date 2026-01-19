
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.IO;

[System.Serializable]
public class MovementData
{
    public List<PositionRecord> positions = new List<PositionRecord>();
}

[System.Serializable]
public class PositionRecord
{
    public float x;
    public float y;
    public float z;
    public float timestamp;

    public PositionRecord(Vector3 position, float time)
    {
        x = position.x;
        y = position.y;
        z = position.z;
        timestamp = time;
    }

    public Vector3 ToVector3()
    {
        return new Vector3(x, y, z);
    }
}

public class PlayerMovementTracker : MonoBehaviour
{
    [Header("Tracking Settings")]
    [SerializeField] private float recordInterval = 1f; // record position every 1 second
    [SerializeField] private int maxRecords = 60; // keep last 60 seconds of data
    [SerializeField] private string filename = "player_movement_data.json";

    private MovementData movementData;
    private float recordTimer = 0f;
    private string filepath;

    void Start()
    {
        // set filepath to persistent data path
        filepath = Path.Combine(Application.persistentDataPath, filename);

        // load existing data or create new
        LoadData();

        // start recording coroutine
        StartCoroutine(RecordMovement());
    }

    IEnumerator RecordMovement()
    {
        while (true)
        {
            // wait for interval before recording
            yield return new WaitForSeconds(recordInterval);

            // record current position
            RecordPosition(transform.position);
        }
    }

    void RecordPosition(Vector3 position)
    {
        // create new position record with timestamp
        PositionRecord record = new PositionRecord(position, Time.time);
        movementData.positions.Add(record);

        // keep only recent records to prevent file from getting too large
        if (movementData.positions.Count > maxRecords)
        {
            movementData.positions.RemoveAt(0);
        }

        // save to file every minute
        if (movementData.positions.Count % 60 == 0)
        {
            SaveData();
        }
    }

    void SaveData()
    {
        try
        {
            // convert movement data to json
            string json = JsonUtility.ToJson(movementData, true);
            // write to file
            File.WriteAllText(filepath, json);
            Debug.Log($"Movement data saved to: {filepath}");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"Failed to save movement data: {e.Message}");
        }
    }

    void LoadData()
    {
        // check if file exists
        if (File.Exists(filepath))
        {
            try
            {
                // read json from file
                string json = File.ReadAllText(filepath);
                // convert json back to movement data
                movementData = JsonUtility.FromJson<MovementData>(json);
                Debug.Log($"Loaded {movementData.positions.Count} movement records");
            }
            catch (System.Exception e)
            {
                Debug.LogError($"Failed to load movement data: {e.Message}");
                movementData = new MovementData();
            }
        }
        else
        {
            // create new movement data if no file exists
            movementData = new MovementData();
            Debug.Log("No existing movement data found, creating new file");
        }
    }

    // public method to get recent positions
    public List<Vector3> GetRecentPositions(int count)
    {
        List<Vector3> positions = new List<Vector3>();
        // calculate starting index
        int startIndex = Mathf.Max(0, movementData.positions.Count - count);

        // extract positions from records
        for (int i = startIndex; i < movementData.positions.Count; i++)
        {
            positions.Add(movementData.positions[i].ToVector3());
        }

        return positions;
    }

    // get movement pattern for ai prediction
    public Vector3 PredictNextPosition()
    {
        // need at least 3 positions to predict
        if (movementData.positions.Count < 3)
        {
            return transform.position;
        }

        // simple prediction: calculate average direction of last few moves
        List<Vector3> recent = GetRecentPositions(5);
        Vector3 averageDirection = Vector3.zero;

        // calculate average movement direction
        for (int i = 1; i < recent.Count; i++)
        {
            averageDirection += (recent[i] - recent[i - 1]);
        }

        averageDirection /= (recent.Count - 1);

        // predict next position based on average direction
        return transform.position + averageDirection;
    }

    // get movement data for mdp
    public MovementData GetMovementData()
    {
        return movementData;
    }

    void OnApplicationQuit()
    {
        // save data when quitting
        SaveData();
    }

    void OnDestroy()
    {
        // save data when destroyed
        SaveData();
    }
}
