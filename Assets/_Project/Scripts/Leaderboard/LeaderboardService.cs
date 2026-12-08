using System;
using System.Collections;
using System.Globalization;
using System.Text;
using HoldShift.Core;
using HoldShift.Gameplay;
using UnityEngine;
using UnityEngine.Networking;

namespace HoldShift.Leaderboard
{
    [DisallowMultipleComponent]
    public sealed class LeaderboardService : MonoBehaviour
    {
        [SerializeField] private HoldShiftGame game;
        [SerializeField] private SupabaseSettings settings;

        private string playerId;
        private string editToken;
        private double bestScore;
        private double savedScore;
        private double syncedScore;
        private float syncElapsed;
        private float saveElapsed;
        private bool requestInFlight;
        private bool nameDirty;

        public string PlayerName { get; private set; } = string.Empty;
        public double BestScore => bestScore;
        public bool HasPlayerName => !string.IsNullOrWhiteSpace(PlayerName);
        public LeaderboardEntry[] Entries { get; private set; } = Array.Empty<LeaderboardEntry>();
        public string Status { get; private set; } = string.Empty;

        public event Action<LeaderboardEntry[]> EntriesChanged;
        public event Action<string> StatusChanged;

        private void Awake()
        {
            PersistentSaveData save = PersistentSave.Data;
            PlayerName = save.playerName;
            playerId = save.playerId;
            editToken = save.editToken;

            bool createdCredentials = false;
            if (string.IsNullOrWhiteSpace(playerId))
            {
                playerId = Guid.NewGuid().ToString("D");
                save.playerId = playerId;
                createdCredentials = true;
            }
            if (string.IsNullOrWhiteSpace(editToken))
            {
                editToken = Guid.NewGuid().ToString("N");
                save.editToken = editToken;
                createdCredentials = true;
            }
            if (createdCredentials)
            {
                PersistentSave.Save();
            }

            bestScore = ReadScore(save.bestScore);
            savedScore = bestScore;
            syncedScore = ReadScore(save.syncedScore);
            SetStatus(settings != null && settings.IsConfigured ? "READY" : "OFFLINE MODE");
        }

        private void Start()
        {
            RefreshLeaderboard();
        }

        private void Update()
        {
            if (game != null && game.Score > bestScore)
            {
                bestScore = game.Score;
            }

            saveElapsed += Time.unscaledDeltaTime;
            if (saveElapsed >= 5f)
            {
                saveElapsed = 0f;
                SaveBestScore();
            }

            if (!HasPlayerName || settings == null || !settings.IsConfigured || requestInFlight)
            {
                return;
            }

            syncElapsed += Time.unscaledDeltaTime;
            if (syncElapsed >= settings.SyncIntervalSeconds && (nameDirty || bestScore > syncedScore))
            {
                syncElapsed = 0f;
                StartCoroutine(SyncScore());
            }
        }

        public bool SetPlayerName(string value)
        {
            string normalized = NormalizeName(value);
            if (normalized.Length < 2 || normalized.Length > 12)
            {
                return false;
            }

            if (normalized != PlayerName)
            {
                PlayerName = normalized;
                nameDirty = true;
                PersistentSave.Data.playerName = PlayerName;
                PersistentSave.Save();
            }

            RefreshLeaderboard();
            return true;
        }

        public static string NormalizeName(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return string.Empty;
            }

            StringBuilder result = new();
            foreach (char character in value.Trim().ToUpperInvariant())
            {
                bool valid = character is >= 'A' and <= 'Z' or >= '0' and <= '9' or ' ' or '_' or '-';
                if (valid)
                {
                    result.Append(character);
                }
            }

            return result.ToString().Trim();
        }

        public void RefreshLeaderboard()
        {
            if (settings == null || !settings.IsConfigured)
            {
                SetStatus("OFFLINE MODE");
                return;
            }

            if (!requestInFlight)
            {
                StartCoroutine(GetLeaderboard());
            }
        }

        public void SyncNow()
        {
            if (!HasPlayerName || settings == null || !settings.IsConfigured)
            {
                RefreshLeaderboard();
                return;
            }

            if (!requestInFlight)
            {
                syncElapsed = 0f;
                StartCoroutine(SyncScore());
            }
        }

        private IEnumerator GetLeaderboard()
        {
            requestInFlight = true;
            SetStatus("LOADING...");
            yield return SendRequest("get_leaderboard", "{}", true);
            requestInFlight = false;
        }

        private IEnumerator SyncScore()
        {
            requestInFlight = true;
            SetStatus("SYNCING...");
            double scoreToSync = Math.Floor(bestScore);
            SubmitScoreRequest body = new()
            {
                p_player_id = playerId,
                p_edit_token = editToken,
                p_player_name = PlayerName,
                p_score = scoreToSync
            };

            yield return SendRequest("submit_score", JsonUtility.ToJson(body), true);
            requestInFlight = false;
        }

        private IEnumerator SendRequest(string functionName, string json, bool updatesScore)
        {
            byte[] body = Encoding.UTF8.GetBytes(json);
            using UnityWebRequest request = new(settings.GetFunctionUrl(functionName), UnityWebRequest.kHttpVerbPOST);
            request.uploadHandler = new UploadHandlerRaw(body);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.timeout = settings.RequestTimeoutSeconds;
            request.SetRequestHeader("Content-Type", "application/json");
            settings.ApplyHeaders(request);

            yield return request.SendWebRequest();
            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogWarning($"Leaderboard request failed: {request.responseCode} {request.error}");
                SetStatus("CONNECTION ERROR");
                yield break;
            }

            try
            {
                LeaderboardEntryList list = JsonUtility.FromJson<LeaderboardEntryList>(
                    "{\"items\":" + request.downloadHandler.text + "}");
                Entries = list?.items ?? Array.Empty<LeaderboardEntry>();
                EntriesChanged?.Invoke(Entries);

                if (updatesScore && functionName == "submit_score")
                {
                    double submittedScore = JsonUtility.FromJson<SubmitScoreRequest>(json).p_score;
                    syncedScore = Math.Max(syncedScore, submittedScore);
                    nameDirty = false;
                    PersistentSave.Data.syncedScore = syncedScore.ToString("R", CultureInfo.InvariantCulture);
                    PersistentSave.Save();
                }

                SetStatus("ONLINE");
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"Leaderboard response could not be read: {exception.Message}");
                SetStatus("CONNECTION ERROR");
            }
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused)
            {
                SaveBestScore();
                if (HasPlayerName && !requestInFlight && (nameDirty || bestScore > syncedScore))
                {
                    StartCoroutine(SyncScore());
                }
            }
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused)
            {
                SaveBestScore();
            }
        }

        private void SetStatus(string value)
        {
            if (Status == value)
            {
                return;
            }

            Status = value;
            StatusChanged?.Invoke(Status);
        }

        private void SaveBestScore()
        {
            if (Math.Abs(bestScore - savedScore) < 0.001d)
            {
                return;
            }

            savedScore = bestScore;
            PersistentSave.Data.bestScore = bestScore.ToString("R", CultureInfo.InvariantCulture);
            PersistentSave.Save();
        }

        private static double ReadScore(string value)
        {
            return double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture,
                out double score) && score >= 0d && !double.IsInfinity(score)
                ? score
                : 0d;
        }
    }

    [Serializable]
    public sealed class SubmitScoreRequest
    {
        public string p_player_id;
        public string p_edit_token;
        public string p_player_name;
        public double p_score;
    }

    [Serializable]
    public sealed class LeaderboardEntry
    {
        public int rank;
        public string player_name;
        public double score;
        public string updated_at;
    }

    [Serializable]
    public sealed class LeaderboardEntryList
    {
        public LeaderboardEntry[] items;
    }
}
