using UnityEngine;

namespace HoldShift.Leaderboard
{
    [CreateAssetMenu(fileName = "SupabaseSettings_Public", menuName = "HoldShift/Leaderboard/Supabase Settings")]
    public sealed class SupabaseSettings : ScriptableObject
    {
        [SerializeField] private string projectUrl = string.Empty;
        [SerializeField] private string publishableKey = string.Empty;
        [SerializeField, Min(15f)] private float syncIntervalSeconds = 45f;
        [SerializeField, Min(3)] private int requestTimeoutSeconds = 12;

        public float SyncIntervalSeconds => syncIntervalSeconds;
        public int RequestTimeoutSeconds => requestTimeoutSeconds;
        public bool IsConfigured => !string.IsNullOrWhiteSpace(projectUrl) &&
                                    !string.IsNullOrWhiteSpace(publishableKey);

        public string GetFunctionUrl(string functionName)
        {
            string baseUrl = projectUrl.Trim().TrimEnd('/');
            const string restSuffix = "/rest/v1";
            if (baseUrl.EndsWith(restSuffix, System.StringComparison.OrdinalIgnoreCase))
            {
                baseUrl = baseUrl.Substring(0, baseUrl.Length - restSuffix.Length);
            }

            return baseUrl + restSuffix + "/rpc/" + functionName;
        }

        public void ApplyHeaders(UnityEngine.Networking.UnityWebRequest request)
        {
            string key = publishableKey.Trim();
            request.SetRequestHeader("apikey", key);
            if (key.StartsWith("eyJ", System.StringComparison.Ordinal))
            {
                request.SetRequestHeader("Authorization", "Bearer " + key);
            }
        }
    }
}
