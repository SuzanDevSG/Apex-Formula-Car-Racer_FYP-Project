using System.Collections.Generic;
using System.IO;
using UnityEngine;

public class LevelManager : MonoBehaviour
{
    [Header("Lap Tracking")]
    public int currentLap = 0;
    public int currentRaceTrackId = 1;
    public float currentLapTime = 0f;
    public float bestLapTime = float.MaxValue;
    public bool isLapActive = false;
    public bool hasStartedLap = false;

    [Header("Save Settings")]
    public string saveFileName = "LapTimes.json";
    private string savePath;

    private List<float> lapTimes = new List<float>();
    private float lapStartTime = 0f;

    [System.Serializable]
    public class LapTimeData
    {
        public int lapNumber;
        // Store lapTime as formatted string to ensure JSON shows one decimal place
        public string lapTime;
        public string timestamp;
    }

    [System.Serializable]
    public class LapTimesContainer
    {
        public List<LapTimeData> lapTimes = new List<LapTimeData>();
        public float bestTime = float.MaxValue;
    }

    private LapTimesContainer sessionData = new LapTimesContainer();

    private static LevelManager instance;

    private void Awake()
    {
        // Singleton pattern
        if (instance == null)
        {
            instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }

        // Set up save path
        savePath = Path.Combine(Application.persistentDataPath, saveFileName);
        LoadLapTimes();
    }

    private void Start()
    {
        Debug.Log($"[LevelManager] Initialized. Save Path: {savePath}");
    }

    private void Update()
    {
        // Update current lap time if lap is active
        if (isLapActive)
        {
            currentLapTime = Time.time - lapStartTime;
        }
    }

    /// <summary>
    /// Start a new lap timer
    /// </summary>
    public void StartLap()
    {
        currentLap++;
        lapStartTime = Time.time;
        currentLapTime = 0f;
        isLapActive = true;
        hasStartedLap = true;

        Debug.Log($"[LevelManager] Lap {currentLap} started");
    }

    /// <summary>
    /// Complete current lap and record the time
    /// </summary>
    public void CompleteLap()
    {
        if (!isLapActive)
        {
            Debug.LogWarning("[LevelManager] No active lap to complete");
            return;
        }

        currentLapTime = Time.time - lapStartTime;
        isLapActive = false;

        // Round lap time to 1 decimal place for storage
        float roundedLapTime = (float)System.Math.Round(currentLapTime, 1);
        lapTimes.Add(roundedLapTime);

        // Update best lap time
        if (roundedLapTime < bestLapTime)
        {
            bestLapTime = roundedLapTime;
        }

        // Add to session data (store lapTime as formatted string with 1 decimal)
        LapTimeData lapData = new LapTimeData
        {
            lapNumber = currentLap,
            lapTime = roundedLapTime.ToString("0.0"),
            timestamp = System.DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
        };

        sessionData.lapTimes.Add(lapData);
        sessionData.bestTime = bestLapTime;
        // Persist immediately so saved JSON uses the formatted lapTime
        SaveLapTimes();

        // Queue the lap for offline-first upload to the backend.
        if (LapSyncService.Instance != null)
            LapSyncService.Instance.QueueLap(currentRaceTrackId, roundedLapTime);

        Debug.Log($"[LevelManager] Lap {currentLap} completed in {FormatTime(roundedLapTime)}. Best: {FormatTime(bestLapTime)}");
    }

    /// <summary>
    /// Reset all lap data
    /// </summary>
    public void ResetLapData()
    {
        currentLap = 0;
        currentLapTime = 0f;
        bestLapTime = float.MaxValue;
        isLapActive = false;
        hasStartedLap = false;
        lapTimes.Clear();
        sessionData.lapTimes.Clear();
        sessionData.bestTime = float.MaxValue;

        Debug.Log("[LevelManager] Lap data reset");
    }

    /// <summary>
    /// Get all lap times
    /// </summary>
    public List<float> GetAllLapTimes()
    {
        return new List<float>(lapTimes);
    }

    /// <summary>
    /// Get average lap time
    /// </summary>
    public float GetAverageLapTime()
    {
        if (lapTimes.Count == 0) return 0f;

        float totalTime = 0f;
        foreach (float time in lapTimes)
        {
            totalTime += time;
        }

        return totalTime / lapTimes.Count;
    }
     
    /// <summary>
    /// Format time to MM:SS.s format (1 decimal place)
    /// </summary>
    public static string FormatTime(float timeInSeconds)
    {
        int minutes = Mathf.FloorToInt(timeInSeconds / 60f);
        float seconds = timeInSeconds % 60f;
        return $"{minutes:00}:{seconds:00.0}";
    }

    /// <summary>
    /// Save lap times to JSON file
    /// </summary>
    public void SaveLapTimes()
    {
        try
        {
            string json = JsonUtility.ToJson(sessionData, true);
            File.WriteAllText(savePath, json);
            Debug.Log($"[LevelManager] Lap times saved to {savePath}");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[LevelManager] Failed to save lap times: {e.Message}");
        }
    }

    /// <summary>
    /// Load lap times from JSON file
    /// </summary>
    public void LoadLapTimes()
    {
        try
        {
            if (File.Exists(savePath))
            {
                string json = File.ReadAllText(savePath);
                sessionData = JsonUtility.FromJson<LapTimesContainer>(json);
                
                // Restore best time from loaded data
                if (sessionData.lapTimes.Count > 0)
                {
                    bestLapTime = sessionData.bestTime;
                    Debug.Log($"[LevelManager] Lap times loaded. Best: {FormatTime(bestLapTime)}");
                }
            }
            else
            {
                sessionData = new LapTimesContainer();
                Debug.Log("[LevelManager] No previous lap times found. Starting fresh.");
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[LevelManager] Failed to load lap times: {e.Message}");
            sessionData = new LapTimesContainer();
        }
    }

    /// <summary>
    /// Clear all saved data
    /// </summary>
    public void ClearSavedData()
    {
        try
        {
            if (File.Exists(savePath))
            {
                File.Delete(savePath);
                sessionData = new LapTimesContainer();
                Debug.Log("[LevelManager] Saved lap times cleared");
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[LevelManager] Failed to clear saved data: {e.Message}");
        }
    }

    /// <summary>
    /// Get singleton instance
    /// </summary>
    public static LevelManager Instance
    {
        get { return instance; }
    }
}
