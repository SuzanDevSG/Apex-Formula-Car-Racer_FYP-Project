using UnityEngine;

public class CheckpointTrigger : MonoBehaviour
{
    [Header("Checkpoint Settings")]
    public bool isFinishLine = false;
    public int checkpointIndex = 0;

    private void OnTriggerEnter(Collider other)
    {
        // Check if it's the car
        if (other.CompareTag("Player") || other.GetComponent<CarController>() != null)
        {
            if (isFinishLine)
            {
                HandleFinishLine(other.gameObject);
            }
            else
            {
                HandleCheckpoint(other.gameObject);
            }
        }
    }

    private void HandleCheckpoint(GameObject car)
    {
        // For checkpoint tracking if needed
        Debug.Log($"[Checkpoint] Car passed checkpoint {checkpointIndex}");
    }

    private void HandleFinishLine(GameObject car)
    {
        LevelManager levelManager = LevelManager.Instance;

        if (levelManager == null)
        {
            Debug.LogError("[CheckpointTrigger] LevelManager instance not found");
            return;
        }

        // If this is the first lap, start the lap timer
        if (!levelManager.hasStartedLap)
        {
            levelManager.StartLap();
            Debug.Log("[CheckpointTrigger] First lap started at finish line");
        }
        else if (levelManager.isLapActive)
        {
            // Complete current lap and start new one
            levelManager.CompleteLap();
            levelManager.StartLap();
            levelManager.SaveLapTimes();
            Debug.Log("[CheckpointTrigger] Lap completed, new lap started");
        }
    }
}
