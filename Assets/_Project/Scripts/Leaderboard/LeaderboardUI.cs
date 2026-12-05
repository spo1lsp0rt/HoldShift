using System;
using HoldShift.Gameplay;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HoldShift.Leaderboard
{
    [DisallowMultipleComponent]
    public sealed class LeaderboardUI : MonoBehaviour
    {
        [SerializeField] private LeaderboardService service;
        [SerializeField] private GameObject panel;
        [SerializeField] private Button openButton;
        [SerializeField] private Button closeButton;
        [SerializeField] private Button syncButton;
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private TMP_Text bestText;
        [SerializeField] private GameObject[] rows = Array.Empty<GameObject>();
        [SerializeField] private TMP_Text[] rankTexts = Array.Empty<TMP_Text>();
        [SerializeField] private TMP_Text[] nameTexts = Array.Empty<TMP_Text>();
        [SerializeField] private TMP_Text[] scoreTexts = Array.Empty<TMP_Text>();

        private void Awake()
        {
            openButton?.onClick.AddListener(Open);
            closeButton?.onClick.AddListener(Close);
            syncButton?.onClick.AddListener(SyncNow);
        }

        private void OnEnable()
        {
            if (service != null)
            {
                service.EntriesChanged += ShowEntries;
                service.StatusChanged += ShowStatus;
                ShowEntries(service.Entries);
                ShowStatus(service.Status);
            }
        }

        private void Start()
        {
            Close();
        }

        private void OnDisable()
        {
            if (service != null)
            {
                service.EntriesChanged -= ShowEntries;
                service.StatusChanged -= ShowStatus;
            }
        }

        private void OnDestroy()
        {
            openButton?.onClick.RemoveListener(Open);
            closeButton?.onClick.RemoveListener(Close);
            syncButton?.onClick.RemoveListener(SyncNow);
        }

        private void Update()
        {
            if (service != null && bestText != null)
            {
                string value = "YOUR BEST  " + HoldShiftGame.FormatScore(service.BestScore);
                if (bestText.text != value)
                {
                    bestText.text = value;
                }
            }
        }

        private void Open()
        {
            panel?.SetActive(true);
            openButton?.gameObject.SetActive(false);
            service?.RefreshLeaderboard();
        }

        private void Close()
        {
            panel?.SetActive(false);
            openButton?.gameObject.SetActive(true);
        }

        private void SyncNow()
        {
            service?.SyncNow();
        }

        private void ShowEntries(LeaderboardEntry[] entries)
        {
            for (int index = 0; index < rows.Length; index++)
            {
                bool hasEntry = entries != null && index < entries.Length;
                rows[index]?.SetActive(hasEntry);
                if (!hasEntry)
                {
                    continue;
                }

                LeaderboardEntry entry = entries[index];
                if (index < rankTexts.Length && rankTexts[index] != null)
                {
                    rankTexts[index].text = entry.rank.ToString();
                }
                if (index < nameTexts.Length && nameTexts[index] != null)
                {
                    nameTexts[index].text = entry.player_name;
                }
                if (index < scoreTexts.Length && scoreTexts[index] != null)
                {
                    scoreTexts[index].text = HoldShiftGame.FormatScore(entry.score);
                }
            }
        }

        private void ShowStatus(string status)
        {
            if (statusText != null)
            {
                statusText.text = status;
            }
        }
    }
}
