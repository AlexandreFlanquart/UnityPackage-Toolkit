using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

namespace MyUnityPackage.Toolkit
{
    /// <summary>
    /// View of a tutorial popup, used twice by the TutorialCanvas prefab: the spotlight bubble and the large panel.
    /// Every reference except the body text is optional; unused buttons and media are hidden.
    /// Driven by <see cref="TutorialManager"/>.
    /// </summary>
    [RequireComponent(typeof(RectTransform), typeof(CanvasGroup))]
    public class TutorialPopup : MonoBehaviour
    {
        [Tooltip("Optional title.")]
        [SerializeField] private TextMeshProUGUI titleText;

        [Tooltip("Body text.")]
        [SerializeField] private TextMeshProUGUI bodyText;

        [Tooltip("Optional step counter (\"2/5\"). Hidden for single-step tutorials and panels.")]
        [SerializeField] private TextMeshProUGUI stepCounterText;

        [Tooltip("Optional illustration.")]
        [SerializeField] private Image image;

        [Tooltip("Optional RawImage displaying the video.")]
        [SerializeField] private RawImage videoImage;

        [Tooltip("Optional VideoPlayer feeding the RawImage (render mode forced to API Only, audio off).")]
        [SerializeField] private VideoPlayer videoPlayer;

        [Tooltip("Optional Next button.")]
        [SerializeField] private Button nextButton;

        [Tooltip("Optional Skip button.")]
        [SerializeField] private Button skipButton;

        [Tooltip("Optional Close button.")]
        [SerializeField] private Button closeButton;

        [Tooltip("Optional speaker button replaying the voice line.")]
        [SerializeField] private Button voiceButton;

        private RectTransform _rectTransform;
        private CanvasGroup _canvasGroup;

        /// <summary>Raised by the Next button.</summary>
        public event Action NextClicked;
        /// <summary>Raised by the Skip button.</summary>
        public event Action SkipClicked;
        /// <summary>Raised by the Close button.</summary>
        public event Action CloseClicked;
        /// <summary>Raised by the speaker button.</summary>
        public event Action VoiceClicked;

        /// <summary>RectTransform of the popup.</summary>
        public RectTransform RectTransform => _rectTransform != null ? _rectTransform : _rectTransform = (RectTransform)transform;

        private void Awake()
        {
            if (nextButton != null) nextButton.onClick.AddListener(() => NextClicked?.Invoke());
            if (skipButton != null) skipButton.onClick.AddListener(() => SkipClicked?.Invoke());
            if (closeButton != null) closeButton.onClick.AddListener(() => CloseClicked?.Invoke());
            if (voiceButton != null) voiceButton.onClick.AddListener(() => VoiceClicked?.Invoke());

            if (videoPlayer != null)
            {
                videoPlayer.playOnAwake = false;
                videoPlayer.renderMode = VideoRenderMode.APIOnly;
                videoPlayer.audioOutputMode = VideoAudioOutputMode.None;
                videoPlayer.isLooping = true;
                videoPlayer.prepareCompleted += OnVideoPrepared;
                videoPlayer.errorReceived += OnVideoError;
            }
        }

        private void OnDestroy()
        {
            if (videoPlayer != null)
            {
                videoPlayer.prepareCompleted -= OnVideoPrepared;
                videoPlayer.errorReceived -= OnVideoError;
            }
        }

        /// <summary>Sets the title (hidden when empty) and the body text.</summary>
        public void SetTexts(string title, string body)
        {
            if (titleText != null)
            {
                titleText.text = title;
                titleText.gameObject.SetActive(!string.IsNullOrEmpty(title));
            }
            if (bodyText != null) bodyText.text = body;
        }

        /// <summary>Shows "current/total", or hides the counter when <paramref name="total"/> is 1 or less.</summary>
        public void SetStepCounter(int current, int total)
        {
            if (stepCounterText == null) return;
            bool show = total > 1;
            stepCounterText.gameObject.SetActive(show);
            if (show) stepCounterText.text = $"{current}/{total}";
        }

        /// <summary>Shows only the requested buttons.</summary>
        public void SetButtons(bool next, bool skip, bool close, bool voice)
        {
            SetActive(nextButton, next);
            SetActive(skipButton, skip);
            SetActive(closeButton, close);
            SetActive(voiceButton, voice);
        }

        /// <summary>
        /// Shows the video (<paramref name="url"/> first, then <paramref name="clip"/>), otherwise the sprite,
        /// otherwise no media. A relative url is resolved from StreamingAssets.
        /// </summary>
        public void SetMedia(Sprite sprite, VideoClip clip, string url)
        {
            StopVideo();
            bool hasVideo = videoPlayer != null && videoImage != null && (!string.IsNullOrEmpty(url) || clip != null);

            if (image != null)
            {
                image.sprite = sprite;
                image.gameObject.SetActive(!hasVideo && sprite != null);
            }
            if (!hasVideo) return;

            if (!string.IsNullOrEmpty(url))
            {
                videoPlayer.source = VideoSource.Url;
                videoPlayer.url = url.Contains("://") ? url : $"{Application.streamingAssetsPath}/{url}";
            }
            else
            {
                videoPlayer.source = VideoSource.VideoClip;
                videoPlayer.clip = clip;
            }
            // Shown once the first frame is ready, so no blank frame flashes.
            videoImage.texture = null;
            videoImage.gameObject.SetActive(true);
            videoImage.enabled = false;
            videoPlayer.Prepare();
        }

        /// <summary>Shows the popup, fully opaque.</summary>
        public void Show()
        {
            gameObject.SetActive(true);
            SetAlpha(1f);
        }

        /// <summary>Sets the popup opacity. Its buttons only react once it is fully opaque.</summary>
        public void SetAlpha(float alpha)
        {
            if (_canvasGroup == null) _canvasGroup = GetComponent<CanvasGroup>();
            _canvasGroup.alpha = alpha;
            _canvasGroup.interactable = alpha >= 1f;
            _canvasGroup.blocksRaycasts = alpha >= 1f;
        }

        /// <summary>Stops the video and hides the popup.</summary>
        public void Hide()
        {
            StopVideo();
            gameObject.SetActive(false);
        }

        private void StopVideo()
        {
            if (videoPlayer != null && (videoPlayer.isPlaying || videoPlayer.isPrepared)) videoPlayer.Stop();
            if (videoImage != null)
            {
                videoImage.texture = null;
                videoImage.gameObject.SetActive(false);
            }
        }

        private void OnVideoPrepared(VideoPlayer source)
        {
            videoImage.texture = source.texture;
            videoImage.enabled = true;
            source.Play();
        }

        private void OnVideoError(VideoPlayer source, string message)
        {
            MUPLogger.Warning($"TutorialPopup: video '{source.url}{(source.clip != null ? source.clip.name : string.Empty)}' failed ({message}), hidden.", this);
            StopVideo();
        }

        private static void SetActive(Component component, bool active)
        {
            if (component != null) component.gameObject.SetActive(active);
        }
    }
}
