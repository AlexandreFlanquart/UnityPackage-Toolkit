using UnityEngine;
using UnityEngine.Video;

namespace MyUnityPackage.Toolkit
{
    /// <summary>
    /// Large explanation panel shown the first time a screen opens: title, text, image or video, voice.
    /// Put it on the screen root, then tick <c>playOnFirstEnable</c> or call <see cref="Play"/> / <see cref="Replay"/>.
    /// Played by the scene's <see cref="TutorialManager"/>.
    /// </summary>
    public class TutorialPanel : MonoBehaviour
    {
        [Tooltip("Stable id stored in the 'seen' list. Never change it once shipped. Empty = GameObject name.")]
        [SerializeField] private string id;

        [Tooltip("Shows the panel when this screen is enabled, unless it was already seen.")]
        [SerializeField] private bool playOnFirstEnable = true;

        [Tooltip("Shows the panel when the screen holding it is shown (CanvasHelper of a UI_Base, itself or a parent), " +
                 "unless it was already seen. Use it for screens opened with UI_Base.Show(), which never re-enable their GameObject.")]
        [SerializeField] private bool playOnFirstShow;

        [Tooltip("Panel title.")]
        [SerializeField] private string title;

        [Tooltip("Optional localization term (see ToolkitLocalization) overriding the title.")]
        [SerializeField] private string titleTerm;

        [Tooltip("Panel text.")]
        [SerializeField, TextArea(3, 8)] private string text;

        [Tooltip("Optional localization term (see ToolkitLocalization) overriding the text.")]
        [SerializeField] private string textTerm;

        [Tooltip("Optional illustration, shown when there is no video.")]
        [SerializeField] private Sprite image;

        [Tooltip("Optional video clip, played muted in a loop.")]
        [SerializeField] private VideoClip video;

        [Tooltip("Optional video path relative to StreamingAssets (or a full http URL). Takes priority over the clip; " +
                 "required on WebGL, where VideoClip assets are not supported.")]
        [SerializeField] private string videoUrl;

        [Tooltip("Optional voice line read by the speaker button (or automatically if the manager says so).")]
        [SerializeField] private VoiceLineSO voice;

        /// <summary>Id stored in the 'seen' list.</summary>
        public string Id => string.IsNullOrEmpty(id) ? name : id;
        /// <summary>Raw title.</summary>
        public string Title => title;
        /// <summary>Optional localization term overriding <see cref="Title"/>.</summary>
        public string TitleTerm => titleTerm;
        /// <summary>Raw text.</summary>
        public string Text => text;
        /// <summary>Optional localization term overriding <see cref="Text"/>.</summary>
        public string TextTerm => textTerm;
        /// <summary>Optional illustration.</summary>
        public Sprite Image => image;
        /// <summary>Optional video clip.</summary>
        public VideoClip Video => video;
        /// <summary>Optional video path relative to StreamingAssets, or a full URL.</summary>
        public string VideoUrl => videoUrl;
        /// <summary>Optional voice line.</summary>
        public VoiceLineSO Voice => voice;

        private CanvasHelper _screen;

        private void OnEnable()
        {
            if (playOnFirstEnable) Play();
            if (playOnFirstShow) _screen = TutorialScreen.ListenShown(this, Play);
        }

        private void OnDisable()
        {
            TutorialScreen.StopListening(_screen, Play);
            _screen = null;
        }

        /// <summary>Queues the panel unless it was already seen.</summary>
        public void Play()
        {
            Request(false);
        }

        /// <summary>Queues the panel even if it was already seen (e.g. from an info button).</summary>
        public void Replay()
        {
            Request(true);
        }

        private void Request(bool force)
        {
            var manager = ServiceLocator.GetService<TutorialManager>();
            if (manager == null)
            {
                MUPLogger.Warning($"TutorialPanel '{Id}': no TutorialManager in the scene, add the TutorialCanvas prefab.", this);
                return;
            }
            manager.Play(this, force);
        }
    }
}
