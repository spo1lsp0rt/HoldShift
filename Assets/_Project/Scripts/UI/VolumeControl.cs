using System.Collections;
using HoldShift.Audio;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HoldShift.UI
{
    [DisallowMultipleComponent]
    public sealed class VolumeControl : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
        IPointerDownHandler, IPointerUpHandler
    {
        [SerializeField] private Slider volumeSlider;
        [SerializeField] private Button muteButton;
        [SerializeField] private CanvasGroup popup;
        [SerializeField] private RectTransform popupRoot;
        [SerializeField] private Graphic hoverHitArea;
        [SerializeField] private Image volumeIcon;
        [SerializeField] private Sprite volumeSprite;
        [SerializeField] private Sprite mutedVolumeSprite;
        [SerializeField, Min(0f)] private float hideDelay = 0.12f;
        [SerializeField, Min(0.01f)] private float animationDuration = 0.14f;

        private AmbientPlaylistPlayer player;
        private Coroutine hideRoutine;
        private Coroutine animationRoutine;
        private bool pointerInside;
        private bool pointerPressed;
        private bool expanded;

        private void Awake()
        {
            volumeSlider?.onValueChanged.AddListener(ChangeVolume);
            muteButton?.onClick.AddListener(ToggleMute);
            CollapseImmediately();
        }

        private void OnEnable()
        {
            AmbientPlaylistPlayer.InstanceChanged += Bind;
            Bind(AmbientPlaylistPlayer.Instance);
        }

        private void OnDisable()
        {
            AmbientPlaylistPlayer.InstanceChanged -= Bind;
            Bind(null);
            pointerInside = false;
            pointerPressed = false;
            CancelHide();
            if (animationRoutine != null)
            {
                StopCoroutine(animationRoutine);
                animationRoutine = null;
            }
            CollapseImmediately();
        }

        private void OnDestroy()
        {
            volumeSlider?.onValueChanged.RemoveListener(ChangeVolume);
            muteButton?.onClick.RemoveListener(ToggleMute);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            pointerInside = true;
            CancelHide();
            SetExpanded(true);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            pointerInside = false;
            if (!pointerPressed)
            {
                QueueHide();
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            pointerPressed = true;
            CancelHide();
            SetExpanded(true);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            pointerPressed = false;
            if (!pointerInside)
            {
                QueueHide();
            }
        }

        private void Bind(AmbientPlaylistPlayer newPlayer)
        {
            if (player != null)
            {
                player.VolumeChanged -= ShowVolume;
            }

            player = newPlayer;
            if (player != null)
            {
                player.VolumeChanged += ShowVolume;
            }

            if (volumeSlider != null)
            {
                volumeSlider.interactable = player != null;
            }
            if (muteButton != null)
            {
                muteButton.interactable = player != null;
            }

            ShowVolume(player != null ? player.Volume : 1f);
        }

        private void ChangeVolume(float value)
        {
            player?.SetVolume(value);
        }

        private void ToggleMute()
        {
            player?.ToggleMute();
        }

        private void ShowVolume(float value)
        {
            volumeSlider?.SetValueWithoutNotify(value);
            if (volumeIcon != null)
            {
                Sprite sprite = value <= 0.001f ? mutedVolumeSprite : volumeSprite;
                if (sprite != null)
                {
                    volumeIcon.sprite = sprite;
                }
            }
        }

        private void SetExpanded(bool value)
        {
            if (expanded == value)
            {
                return;
            }

            expanded = value;
            CancelHide();
            if (animationRoutine != null)
            {
                StopCoroutine(animationRoutine);
            }

            if (expanded)
            {
                popup.gameObject.SetActive(true);
                popup.interactable = true;
                popup.blocksRaycasts = true;
                hoverHitArea.raycastTarget = true;
            }
            else
            {
                popup.interactable = false;
                popup.blocksRaycasts = false;
            }

            animationRoutine = StartCoroutine(AnimatePopup(expanded ? 1f : 0f));
        }

        private IEnumerator AnimatePopup(float targetAlpha)
        {
            float startAlpha = popup.alpha;
            float startScale = popupRoot.localScale.x;
            float targetScale = targetAlpha > 0.5f ? 1f : 0.94f;
            float duration = animationDuration * Mathf.Max(0.15f, Mathf.Abs(targetAlpha - startAlpha));
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                t = t * t * (3f - 2f * t);
                popup.alpha = Mathf.Lerp(startAlpha, targetAlpha, t);
                float scale = Mathf.Lerp(startScale, targetScale, t);
                popupRoot.localScale = new Vector3(scale, scale, 1f);
                yield return null;
            }

            popup.alpha = targetAlpha;
            popupRoot.localScale = targetAlpha > 0.5f ? Vector3.one : new Vector3(0.94f, 0.94f, 1f);
            animationRoutine = null;
            if (!expanded)
            {
                popup.gameObject.SetActive(false);
                hoverHitArea.raycastTarget = false;
            }
        }

        private void QueueHide()
        {
            CancelHide();
            hideRoutine = StartCoroutine(HideAfterDelay());
        }

        private IEnumerator HideAfterDelay()
        {
            yield return new WaitForSecondsRealtime(hideDelay);
            hideRoutine = null;
            if (!pointerInside && !pointerPressed)
            {
                SetExpanded(false);
            }
        }

        private void CancelHide()
        {
            if (hideRoutine == null)
            {
                return;
            }

            StopCoroutine(hideRoutine);
            hideRoutine = null;
        }

        private void CollapseImmediately()
        {
            expanded = false;
            if (hoverHitArea != null)
            {
                hoverHitArea.raycastTarget = false;
            }
            if (popupRoot != null)
            {
                popupRoot.localScale = new Vector3(0.94f, 0.94f, 1f);
            }
            if (popup != null)
            {
                popup.alpha = 0f;
                popup.interactable = false;
                popup.blocksRaycasts = false;
                popup.gameObject.SetActive(false);
            }
        }
    }
}
