using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>
/// Offline-first lap uploader.
/// Lap records are queued locally (surviving restarts), batched, and POSTed to the
/// backend once connectivity is available. Failed uploads are retried with
/// exponential backoff. The auth token is stored in PlayerPrefs and can be set by a
/// login flow via SetAuthToken().
/// </summary>
public class LapSyncService : MonoBehaviour
{
    public static LapSyncService Instance { get; private set; }

    [Header("Backend")]
    [Tooltip("Base URL of the Apex Formula API. Use the machine's LAN IP for Android builds.")]
    public string baseUrl = "http://localhost:5299";

    [Header("Auth (set by a login flow)")]
    public string authTokenPrefKey = "ApexAuthToken";
    public string userIdPrefKey = "ApexUserId";

    [Header("Sync Settings")]
    [Tooltip("How often to poll for pending uploads when online and idle.")]
    public float syncIntervalSeconds = 5f;
    [Tooltip("Delay after the first failed upload; doubles on each consecutive failure.")]
    public float initialRetryDelaySeconds = 5f;
    [Tooltip("Maximum delay between retries.")]
    public float maxRetryDelaySeconds = 60f;
    [Tooltip("Maximum number of lap records sent in a single request.")]
    public int maxBatchSize = 20;

    [System.Serializable]
    public class LapUploadRecord
    {
        public int userId;
        public int raceTrackId;
        public float timeInSeconds;
        public string deviceId;
        public string queuedAt; // ISO-8601, for diagnostics only; ignored by the backend
    }

    [System.Serializable]
    public class PendingLapQueue
    {
        public List<LapUploadRecord> laps = new List<LapUploadRecord>();
    }

    private const string QueueFileName = "PendingLapUploads.json";

    private readonly List<LapUploadRecord> pending = new List<LapUploadRecord>();
    private string queuePath;
    private bool isSyncing = false;
    private bool authBlocked = false;
    private bool lastSendSucceeded = false;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        queuePath = Path.Combine(Application.persistentDataPath, QueueFileName);
        LoadQueue();
    }

    private void Start()
    {
        StartCoroutine(SyncLoop());
    }

    /// <summary>
    /// Queue a completed lap for upload. Persists immediately so it survives restarts.
    /// </summary>
    public void QueueLap(int raceTrackId, float timeInSeconds)
    {
        if (raceTrackId <= 0 || timeInSeconds <= 0f)
        {
            Debug.LogWarning($"[LapSyncService] Ignoring invalid lap: track {raceTrackId}, {timeInSeconds}s");
            return;
        }

        pending.Add(new LapUploadRecord
        {
            userId = PlayerPrefs.GetInt(userIdPrefKey, 0),
            raceTrackId = raceTrackId,
            timeInSeconds = timeInSeconds,
            deviceId = SystemInfo.deviceUniqueIdentifier,
            queuedAt = System.DateTime.UtcNow.ToString("o")
        });
        SaveQueue();
        Debug.Log($"[LapSyncService] Queued lap: track {raceTrackId}, {timeInSeconds}s. Pending: {pending.Count}");
    }

    /// <summary>
    /// Store the bearer token (and optional user id) from a login flow.
    /// Clears any auth-blocked state so uploads resume.
    /// </summary>
    public void SetAuthToken(string token, int userId = 0)
    {
        PlayerPrefs.SetString(authTokenPrefKey, token ?? "");
        if (userId > 0)
            PlayerPrefs.SetInt(userIdPrefKey, userId);
        PlayerPrefs.Save();
        authBlocked = false;
        Debug.Log("[LapSyncService] Auth token updated. Uploads resume.");
    }

    public int PendingCount { get { return pending.Count; } }

    /// <summary>
    /// Trigger an immediate sync attempt (e.g. on app resume or a manual retry button).
    /// </summary>
    public void FlushNow()
    {
        if (!CanSync() || isSyncing) return;
        StartCoroutine(SendBatchCoroutine());
    }

    private bool CanSync()
    {
        if (authBlocked) return false;
        if (pending.Count == 0) return false;
        if (Application.internetReachability == NetworkReachability.NotReachable) return false;
        if (string.IsNullOrEmpty(PlayerPrefs.GetString(authTokenPrefKey, ""))) return false;
        return true;
    }

    private IEnumerator SyncLoop()
    {
        // Drives idle polling (nothing to send / offline) and the backoff sequence.
        float delay = syncIntervalSeconds;

        while (true)
        {
            yield return new WaitForSeconds(delay);

            if (!CanSync() || isSyncing)
            {
                delay = syncIntervalSeconds; // poll for connectivity/queued laps at the idle rate
                continue;
            }

            yield return SendBatchCoroutine();

            // Exponential backoff on failure (compounding, capped); idle rate on success.
            delay = lastSendSucceeded
                ? syncIntervalSeconds
                : Mathf.Min(Mathf.Max(initialRetryDelaySeconds, delay) * 2f, maxRetryDelaySeconds);
        }
    }

    private IEnumerator SendBatchCoroutine()
    {
        isSyncing = true;
        lastSendSucceeded = false;

        string token = PlayerPrefs.GetString(authTokenPrefKey, "");

        if (pending.Count == 0 || string.IsNullOrEmpty(token))
        {
            isSyncing = false;
            yield break;
        }

        int count = Mathf.Min(maxBatchSize, pending.Count);
        var batch = new PendingLapQueue { laps = pending.GetRange(0, count) };
        string json = JsonUtility.ToJson(batch);

        using (var request = new UnityWebRequest(baseUrl.TrimEnd('/') + "/api/Leaderboard/upload", "POST"))
        {
            byte[] body = Encoding.UTF8.GetBytes(json);
            request.uploadHandler = new UploadHandlerRaw(body);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            request.SetRequestHeader("Authorization", "Bearer " + token);
            request.timeout = 15;

            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                pending.RemoveRange(0, count);
                SaveQueue();
                lastSendSucceeded = true;
                Debug.Log($"[LapSyncService] Uploaded {count} lap(s). {pending.Count} remaining.");
            }
            else if (request.responseCode == 401)
            {
                // Token expired/rejected - stop hammering the server until re-login.
                authBlocked = true;
                Debug.LogWarning("[LapSyncService] Auth token rejected (401). Pausing uploads until SetAuthToken is called.");
            }
            else
            {
                Debug.LogWarning($"[LapSyncService] Upload failed: {request.error} (HTTP {request.responseCode}). Retrying with backoff.");
            }
        }

        isSyncing = false;
    }

    private void SaveQueue()
    {
        try
        {
            var container = new PendingLapQueue { laps = pending };
            File.WriteAllText(queuePath, JsonUtility.ToJson(container, true));
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[LapSyncService] Failed to save queue: {e.Message}");
        }
    }

    private void LoadQueue()
    {
        try
        {
            if (File.Exists(queuePath))
            {
                string json = File.ReadAllText(queuePath);
                var container = JsonUtility.FromJson<PendingLapQueue>(json);
                if (container != null && container.laps != null)
                {
                    pending.AddRange(container.laps);
                    Debug.Log($"[LapSyncService] Loaded {pending.Count} pending lap(s) from {queuePath}");
                    return;
                }
            }

            Debug.Log("[LapSyncService] No pending laps found. Starting fresh.");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[LapSyncService] Failed to load queue: {e.Message}");
        }
    }
}
