using HoldShift.Core;
using HoldShift.Gameplay;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HoldShift.Leaderboard
{
    [DisallowMultipleComponent]
    public sealed class LeaderboardNameGate : MonoBehaviour
    {
        [SerializeField] private LeaderboardService service;
        [SerializeField] private ShiftInputController gameplayInput;
        [SerializeField] private HoldShiftGame game;
        [SerializeField] private GameObject gate;
        [SerializeField] private TMP_InputField nameInput;
        [SerializeField] private Button confirmButton;
        [SerializeField] private TMP_Text errorText;

        private void Awake()
        {
            confirmButton?.onClick.AddListener(Confirm);
            if (nameInput != null)
            {
                nameInput.onValueChanged.AddListener(ValidateName);
                nameInput.onSubmit.AddListener(SubmitName);
            }
        }

        private void Start()
        {
            if (service != null && service.HasPlayerName)
            {
                UnlockGame();
                return;
            }

            gate?.SetActive(true);
            if (gameplayInput != null)
            {
                gameplayInput.enabled = false;
            }
            if (game != null)
            {
                game.enabled = false;
            }

            ValidateName(nameInput != null ? nameInput.text : string.Empty);
            if (nameInput != null && EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(nameInput.gameObject);
                nameInput.ActivateInputField();
            }
        }

        private void OnDestroy()
        {
            confirmButton?.onClick.RemoveListener(Confirm);
            if (nameInput != null)
            {
                nameInput.onValueChanged.RemoveListener(ValidateName);
                nameInput.onSubmit.RemoveListener(SubmitName);
            }
        }

        private void ValidateName(string value)
        {
            string normalized = LeaderboardService.NormalizeName(value);
            if (nameInput != null && value != normalized)
            {
                int caret = nameInput.caretPosition;
                nameInput.SetTextWithoutNotify(normalized);
                nameInput.caretPosition = Mathf.Min(caret, normalized.Length);
            }

            bool valid = normalized.Length >= 2 && normalized.Length <= 12;
            if (confirmButton != null)
            {
                confirmButton.interactable = valid;
            }
            if (valid && errorText != null)
            {
                errorText.text = string.Empty;
            }
        }

        private void SubmitName(string _)
        {
            if (confirmButton != null && confirmButton.interactable)
            {
                Confirm();
            }
        }

        private void Confirm()
        {
            if (service == null || nameInput == null || !service.SetPlayerName(nameInput.text))
            {
                if (errorText != null)
                {
                    errorText.text = "USE 2-12 A-Z CHARACTERS";
                }
                return;
            }

            UnlockGame();
        }

        private void UnlockGame()
        {
            gate?.SetActive(false);
            if (gameplayInput != null)
            {
                gameplayInput.enabled = true;
            }
            if (game != null)
            {
                game.enabled = true;
            }
        }
    }
}
