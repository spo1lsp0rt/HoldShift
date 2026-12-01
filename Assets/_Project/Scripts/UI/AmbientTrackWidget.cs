using HoldShift.Audio;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace HoldShift.UI
{
    [DisallowMultipleComponent]
    public sealed class AmbientTrackWidget : MonoBehaviour
    {
        [SerializeField] private TMP_Text trackName;
        [SerializeField] private Button previousButton;
        [SerializeField] private Button nextButton;
        [SerializeField] private InputActionAsset controls;
        [SerializeField] private string previousActionName = "Player/PreviousTrack";
        [SerializeField] private string nextActionName = "Player/NextTrack";

        private AmbientPlaylistPlayer player;
        private InputAction previousAction;
        private InputAction nextAction;

        private void Awake()
        {
            previousButton?.onClick.AddListener(Previous);
            nextButton?.onClick.AddListener(Next);
            previousAction = controls != null ? controls.FindAction(previousActionName, true) : null;
            nextAction = controls != null ? controls.FindAction(nextActionName, true) : null;
        }

        private void OnEnable()
        {
            if (previousAction != null)
            {
                previousAction.performed += Previous;
                previousAction.Enable();
            }

            if (nextAction != null)
            {
                nextAction.performed += Next;
                nextAction.Enable();
            }

            AmbientPlaylistPlayer.InstanceChanged += Bind;
            Bind(AmbientPlaylistPlayer.Instance);
        }

        private void OnDisable()
        {
            if (previousAction != null)
            {
                previousAction.performed -= Previous;
                previousAction.Disable();
            }

            if (nextAction != null)
            {
                nextAction.performed -= Next;
                nextAction.Disable();
            }

            AmbientPlaylistPlayer.InstanceChanged -= Bind;
            Bind(null);
        }

        private void OnDestroy()
        {
            previousButton?.onClick.RemoveListener(Previous);
            nextButton?.onClick.RemoveListener(Next);
        }

        private void Bind(AmbientPlaylistPlayer newPlayer)
        {
            if (player != null)
            {
                player.CurrentTrackChanged -= ShowTrack;
            }

            player = newPlayer;
            if (player != null)
            {
                player.CurrentTrackChanged += ShowTrack;
            }

            bool canSwitch = player != null && player.TrackCount > 1;
            if (previousButton != null)
            {
                previousButton.interactable = canSwitch;
            }

            if (nextButton != null)
            {
                nextButton.interactable = canSwitch;
            }

            ShowTrack(player != null ? player.CurrentTrackName : string.Empty);
        }

        private void Previous()
        {
            player?.Previous();
        }

        private void Next()
        {
            player?.Next();
        }

        private void Previous(InputAction.CallbackContext _)
        {
            Previous();
        }

        private void Next(InputAction.CallbackContext _)
        {
            Next();
        }

        private void ShowTrack(string title)
        {
            if (trackName != null)
            {
                trackName.text = string.IsNullOrWhiteSpace(title) ? "NO AMBIENCE" : title;
            }
        }
    }
}
