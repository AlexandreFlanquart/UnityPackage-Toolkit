using UnityEngine;

namespace MyUnityPackage.Toolkit
{
    /// <summary>
    /// Adjusts this RectTransform to match the device's safe area: the zone not covered by a
    /// camera notch/punch-hole, rounded corners, the status bar, or the system gesture bar
    /// (<see cref="Screen.safeArea"/>, handled natively by iOS/Android and exposed by Unity).
    ///
    /// USAGE: attach to a full-stretch root panel whose parent covers the whole screen (the
    /// Canvas, or a full-screen layer under it). All interactive UI content should be a child of
    /// this panel to automatically inherit the safe area. Full-screen backgrounds stay outside it.
    ///
    /// Per edge, the applied margin is max(system inset, <see cref="MinimumMargin"/>), so a comfort
    /// margin does not stack on top of a small inset (e.g. the iPad Home indicator).
    ///
    /// The layout is computed in Start, then re-applied whenever the safe area, the resolution or
    /// the canvas scale changes. Setting <see cref="MinimumMargin"/> or <see cref="SymmetricSides"/>
    /// also re-applies it.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class SafeAreaFitter : MonoBehaviour
    {
        [Tooltip("Minimum distance kept from every screen edge, in canvas units. " +
                 "Each edge uses max(system inset, this value). 0 = plain safe area.")]
        [SerializeField, Min(0f)] private float minimumMargin;

        [Tooltip("Applies the larger of the left/right margins to both sides, so a one-sided notch in landscape " +
                 "does not shift centered content.")]
        [SerializeField] private bool symmetricSides;

        private RectTransform rectTransform;
        private Canvas rootCanvas;
        private Rect lastSafeArea;
        private Vector2Int lastScreenSize;
        private float lastScaleFactor;

        /// <summary>Minimum distance kept from every screen edge, in canvas units. Re-applies the layout when set.</summary>
        public float MinimumMargin
        {
            get => minimumMargin;
            set
            {
                minimumMargin = Mathf.Max(0f, value);
                ApplySafeArea();
            }
        }

        /// <summary>When true, both sides use the larger of the left/right margins. Re-applies the layout when set.</summary>
        public bool SymmetricSides
        {
            get => symmetricSides;
            set
            {
                symmetricSides = value;
                ApplySafeArea();
            }
        }

        private void Awake()
        {
            rectTransform = GetComponent<RectTransform>();
        }

        // Start, not Awake: the CanvasScaler sets the canvas scale factor in its OnEnable,
        // which may run after this Awake.
        private void Start()
        {
            Canvas canvas = GetComponentInParent<Canvas>();
            rootCanvas = canvas != null ? canvas.rootCanvas : null;
            ApplySafeArea();
        }

        private void LateUpdate()
        {
            // Screen.safeArea raises no event: compare every frame (negligible cost) and only
            // recompute on an actual change (Device Simulator switch, Android split-screen or
            // foldable). LateUpdate because the CanvasScaler updates the scale in its own Update.
            if (rootCanvas == null) return;
            if (Screen.safeArea != lastSafeArea ||
                lastScreenSize.x != Screen.width || lastScreenSize.y != Screen.height ||
                !Mathf.Approximately(lastScaleFactor, rootCanvas.scaleFactor))
            {
                ApplySafeArea();
            }
        }

        private void ApplySafeArea()
        {
            if (rectTransform == null || rootCanvas == null || rootCanvas.scaleFactor <= 0f) return;

            Rect safeArea = Screen.safeArea;
            lastSafeArea = safeArea;
            lastScreenSize = new Vector2Int(Screen.width, Screen.height);
            lastScaleFactor = rootCanvas.scaleFactor;

            // Screen pixels -> canvas units (origin bottom-left, like Screen.safeArea).
            float unitsPerPixel = 1f / rootCanvas.scaleFactor;

            float left = Mathf.Max(safeArea.xMin * unitsPerPixel, minimumMargin);
            float right = Mathf.Max((Screen.width - safeArea.xMax) * unitsPerPixel, minimumMargin);
            float bottom = Mathf.Max(safeArea.yMin * unitsPerPixel, minimumMargin);
            float top = Mathf.Max((Screen.height - safeArea.yMax) * unitsPerPixel, minimumMargin);

            if (symmetricSides)
            {
                left = right = Mathf.Max(left, right);
            }

            rectTransform.anchorMin = Vector2.zero;
            rectTransform.anchorMax = Vector2.one;
            rectTransform.offsetMin = new Vector2(left, bottom);
            rectTransform.offsetMax = new Vector2(-right, -top);

            MUPLogger.LogDebug($"SafeAreaFitter: applied safeArea={safeArea} on '{name}' -> margins L{left:0} R{right:0} T{top:0} B{bottom:0} (screen={Screen.width}x{Screen.height}, scale={rootCanvas.scaleFactor:0.###}).", this);
        }
    }
}
