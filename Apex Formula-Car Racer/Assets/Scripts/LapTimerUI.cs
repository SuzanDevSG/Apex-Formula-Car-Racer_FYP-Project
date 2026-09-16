using TMPro;
using System.Collections.Generic;
using UnityEngine;

public class LapTimerUI : MonoBehaviour
{
    [Header("UI References")]
    public TextMeshProUGUI lapNumberText;
    public TextMeshProUGUI currentLapTimeText;
    public TextMeshProUGUI bestLapTimeText;
    public TextMeshProUGUI lastLapTimeText;
    public TextMeshProUGUI averageLapTimeText;

    private LevelManager levelManager;
    private float lastLapTime = 0f;

    private void Start()
    {
        levelManager = LevelManager.Instance;
        
        if (levelManager == null)
        {
            Debug.LogError("[LapTimerUI] LevelManager instance not found");
            gameObject.SetActive(false);
            return;
        }

        Debug.Log("[LapTimerUI] Initialized");
    }

    private void Update()
    {
        if (levelManager == null) return;

        // Update lap number
        if (lapNumberText != null)
        {
            lapNumberText.text = $"Lap: {levelManager.currentLap}";
        }

        // Update current lap time
        if (currentLapTimeText != null)
        {
            if (levelManager.isLapActive)
            {
                currentLapTimeText.text = $"Current: {LevelManager.FormatTime(levelManager.currentLapTime)}";
                currentLapTimeText.color = Color.white;
            }
            else if (levelManager.currentLap > 0)
            {
                currentLapTimeText.text = $"Current: --:--";
                currentLapTimeText.color = Color.gray;
            }
        }

        // Update best lap time
        if (bestLapTimeText != null)
        {
            if (levelManager.bestLapTime == float.MaxValue)
            {
                bestLapTimeText.text = "Best: --:--";
                bestLapTimeText.color = Color.gray;
            }
            else
            {
                bestLapTimeText.text = $"Best: {LevelManager.FormatTime(levelManager.bestLapTime)}";
                bestLapTimeText.color = Color.yellow;
            }
        }

        // Update last lap time
        if (lastLapTimeText != null)
        {
            List<float> allTimes = levelManager.GetAllLapTimes();
            if (allTimes.Count > 0 && allTimes[allTimes.Count - 1] != lastLapTime)
            {
                lastLapTime = allTimes[allTimes.Count - 1];
                lastLapTimeText.text = $"Last: {LevelManager.FormatTime(lastLapTime)}";
                lastLapTimeText.color = Color.cyan;
            }
            else if (allTimes.Count == 0)
            {
                lastLapTimeText.text = "Last: --:--";
                lastLapTimeText.color = Color.gray;
            }
        }

        // Update average lap time
        if (averageLapTimeText != null)
        {
            float avgTime = levelManager.GetAverageLapTime();
            if (avgTime > 0)
            {
                averageLapTimeText.text = $"Avg: {LevelManager.FormatTime(avgTime)}";
                averageLapTimeText.color = Color.green;
            }
            else
            {
                averageLapTimeText.text = "Avg: --:--";
                averageLapTimeText.color = Color.gray;
            }
        }
    }

    /// <summary>
    /// Display all lap times in console
    /// </summary>
    public void PrintAllLapTimes()
    {
        if (levelManager == null) return;

        List<float> times = levelManager.GetAllLapTimes();
        
        Debug.Log("=== Lap Times Summary ===");
        for (int i = 0; i < times.Count; i++)
        {
            Debug.Log($"Lap {i + 1}: {LevelManager.FormatTime(times[i])}");
        }
        Debug.Log($"Best Lap: {LevelManager.FormatTime(levelManager.bestLapTime)}");
        Debug.Log($"Average: {LevelManager.FormatTime(levelManager.GetAverageLapTime())}");
        Debug.Log("========================");
    }
}
