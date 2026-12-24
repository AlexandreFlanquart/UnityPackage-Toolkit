using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MyUnityPackage.Toolkit
{
    /// <summary>
    /// Full-screen dim layer with a rectangular hole around a target, drawn as a mesh (no stencil, no shader).
    /// Blocks every click outside the hole. A click inside the hole raises <see cref="HoleClicked"/>, or reaches
    /// the element underneath when <see cref="PassThroughHole"/> is set. The target is a UI RectTransform or a world
    /// Transform projected by <see cref="WorldCamera"/>. With <see cref="Dim"/> off, nothing is drawn or blocked but the
    /// hole is still computed. Driven by <see cref="TutorialManager"/>: stretch it over its whole canvas.
    /// </summary>
    // uGUI 2.0's Graphic no longer requires a CanvasRenderer: each concrete Graphic declares it (like Image).
    [RequireComponent(typeof(CanvasRenderer))]
    public class SpotlightMask : Graphic, ICanvasRaycastFilter, IPointerClickHandler
    {
        [Tooltip("Duration of the hole's move from one target to the next, in unscaled seconds. 0 = instant.")]
        [SerializeField, Min(0f)] private float moveDuration = 0.25f;

        [Tooltip("Color of the frame drawn around the hole. Alpha 0 = no frame.")]
        [SerializeField] private Color outlineColor = new Color(1f, 0.8f, 0.25f, 1f);

        [Tooltip("Width of the frame drawn around the hole, in canvas units. 0 = no frame.")]
        [SerializeField, Min(0f)] private float outlineWidth = 4f;

        [Tooltip("Corner radius of the hole, in canvas units. Capped at half the hole's smaller side. 0 = square corners.")]
        [SerializeField, Min(0f)] private float cornerRadius = 16f;

        private const int CornerSegments = 8;

        private Transform _target;
        private RectTransform _uiTarget;     // _target when it is a RectTransform under a Canvas, else null
        private Renderer _worldRenderer;     // bounds source of a world target
        private Collider2D _worldCollider;   // fallback bounds source of a world target without Renderer
        private float _padding;
        private bool _dim = true;
        private bool _hasHole;
        private Rect _hole;
        private Rect _targetHole;
        private Rect _moveFrom;
        private float _moveTime;
        private readonly Vector3[] _corners = new Vector3[4];
        private readonly Vector2[] _arcCenters = new Vector2[4];

        /// <summary>Raised on a click inside the hole while <see cref="PassThroughHole"/> is false.</summary>
        public event Action HoleClicked;

        /// <summary>When true, clicks inside the hole reach the element underneath instead of this layer.</summary>
        public bool PassThroughHole { get; set; }

        /// <summary>Camera projecting world targets. Null = <see cref="Camera.main"/>.</summary>
        public Camera WorldCamera { get; set; }

        /// <summary>
        /// When false, nothing is drawn and every click goes through (the hole is still computed, so the bubble
        /// and the hand keep their place).
        /// </summary>
        public bool Dim
        {
            get => _dim;
            set
            {
                if (_dim == value) return;
                _dim = value;
                SetVerticesDirty();
            }
        }

        /// <summary>True while a hole is drawn.</summary>
        public bool HasHole => _hasHole;

        /// <summary>Current hole (animated), in this RectTransform's local space.</summary>
        public Rect Hole => _hole;

        /// <summary>Hole the animation is heading to: the target's rect plus padding, in this RectTransform's local space.</summary>
        public Rect TargetHole => _targetHole;

        /// <summary>True while the hole travels from one target to the next.</summary>
        public bool IsMoving => _hasHole && _moveTime < moveDuration;

        /// <summary>
        /// Moves the hole onto <paramref name="target"/> (UI RectTransform or world Transform), animated unless
        /// <paramref name="instant"/>.
        /// </summary>
        public void SetTarget(Transform target, float padding, bool instant)
        {
            _target = target;
            _uiTarget = target is RectTransform rect && rect.GetComponentInParent<Canvas>() != null ? rect : null;
            _worldRenderer = _uiTarget == null && target != null ? target.GetComponentInChildren<Renderer>() : null;
            _worldCollider = _uiTarget == null && target != null && _worldRenderer == null ? target.GetComponentInChildren<Collider2D>() : null;
            _padding = padding;
            if (!TryGetTargetRect(out Rect targetRect))
            {
                // Off camera for now: no hole left on the previous target, Tick opens one when it becomes visible.
                _hasHole = false;
                SetVerticesDirty();
                return;
            }

            _targetHole = targetRect;
            if (instant || !_hasHole || moveDuration <= 0f)
            {
                _hole = targetRect;
                _moveTime = moveDuration;
            }
            else
            {
                _moveFrom = _hole;
                _moveTime = 0f;
            }
            _hasHole = true;
            SetVerticesDirty();
        }

        /// <summary>Removes the hole: the whole screen is dimmed and blocked.</summary>
        public void ClearTarget()
        {
            _target = null;
            _uiTarget = null;
            _worldRenderer = null;
            _worldCollider = null;
            _hasHole = false;
            PassThroughHole = false;
            SetVerticesDirty();
        }

        /// <summary>Follows the target (moving, animated or resized) and advances the hole animation. Call once per frame.</summary>
        public void Tick(float unscaledDeltaTime)
        {
            if (!TryGetTargetRect(out Rect targetRect)) return;

            _targetHole = targetRect;
            if (!_hasHole)
            {
                _hole = targetRect;
                _moveTime = moveDuration;
                _hasHole = true;
                SetVerticesDirty();
                return;
            }

            Rect hole = targetRect;
            if (_moveTime < moveDuration)
            {
                _moveTime += unscaledDeltaTime;
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_moveTime / moveDuration));
                hole = new Rect(Vector2.Lerp(_moveFrom.position, targetRect.position, t),
                                Vector2.Lerp(_moveFrom.size, targetRect.size, t));
            }

            if (hole != _hole)
            {
                _hole = hole;
                SetVerticesDirty();
            }
        }

        // The target can live on another canvas (Overlay or Camera) or in the world: go through screen space.
        private bool TryGetTargetRect(out Rect rect)
        {
            rect = default;
            if (_target == null) return false;

            Camera ownCamera = GetCanvasCamera(canvas);
            Vector2 min = new Vector2(float.MaxValue, float.MaxValue);
            Vector2 max = new Vector2(float.MinValue, float.MinValue);

            if (_uiTarget != null)
            {
                Camera targetCamera = GetCanvasCamera(_uiTarget.GetComponentInParent<Canvas>());
                _uiTarget.GetWorldCorners(_corners);
                for (int i = 0; i < 4; i++)
                {
                    Vector2 screenPoint = RectTransformUtility.WorldToScreenPoint(targetCamera, _corners[i]);
                    if (!Encapsulate(screenPoint, ownCamera, ref min, ref max)) return false;
                }
            }
            else
            {
                Camera worldCamera = WorldCamera != null ? WorldCamera : Camera.main;
                if (worldCamera == null) return false;

                // The 8 corners of the world bounds (a flat 2D sprite just gives duplicates).
                Bounds bounds = GetWorldBounds();
                for (int i = 0; i < 8; i++)
                {
                    Vector3 corner = bounds.center + Vector3.Scale(bounds.extents,
                        new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f));
                    Vector3 screenPoint = worldCamera.WorldToScreenPoint(corner);
                    if (screenPoint.z < 0f) return false; // behind the camera
                    if (!Encapsulate(screenPoint, ownCamera, ref min, ref max)) return false;
                }
            }

            rect = Rect.MinMaxRect(min.x - _padding, min.y - _padding, max.x + _padding, max.y + _padding);
            return true;
        }

        private bool Encapsulate(Vector2 screenPoint, Camera ownCamera, ref Vector2 min, ref Vector2 max)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, screenPoint, ownCamera, out Vector2 local))
            {
                return false;
            }
            min = Vector2.Min(min, local);
            max = Vector2.Max(max, local);
            return true;
        }

        // What the player sees of a world target: its first Renderer, else its first Collider2D, else its position.
        private Bounds GetWorldBounds()
        {
            if (_worldRenderer != null) return _worldRenderer.bounds;
            if (_worldCollider != null) return _worldCollider.bounds;
            return new Bounds(_target.position, Vector3.zero);
        }

        private static Camera GetCanvasCamera(Canvas targetCanvas)
        {
            if (targetCanvas == null) return null;
            Canvas root = targetCanvas.rootCanvas;
            return root.renderMode == RenderMode.ScreenSpaceOverlay ? null : root.worldCamera;
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (!_dim) return;

            Rect r = rectTransform.rect;
            Color32 dim = color;
            if (!_hasHole)
            {
                AddQuad(vh, r.xMin, r.yMin, r.xMax, r.yMax, dim);
                return;
            }

            float xMin = Mathf.Clamp(_hole.xMin, r.xMin, r.xMax);
            float xMax = Mathf.Clamp(_hole.xMax, r.xMin, r.xMax);
            float yMin = Mathf.Clamp(_hole.yMin, r.yMin, r.yMax);
            float yMax = Mathf.Clamp(_hole.yMax, r.yMin, r.yMax);

            AddQuad(vh, r.xMin, r.yMin, r.xMax, yMin, dim); // below
            AddQuad(vh, r.xMin, yMax, r.xMax, r.yMax, dim); // above
            AddQuad(vh, r.xMin, yMin, xMin, yMax, dim);     // left
            AddQuad(vh, xMax, yMin, r.xMax, yMax, dim);     // right

            // Rounded corners: fill each corner of the hole between the corner point and the arc.
            float radius = Mathf.Min(cornerRadius, (xMax - xMin) * 0.5f, (yMax - yMin) * 0.5f);
            Vector2[] centers = _arcCenters;
            centers[0] = new Vector2(xMax - radius, yMax - radius); // top right, arc from 0 to 90 degrees
            centers[1] = new Vector2(xMin + radius, yMax - radius); // top left, 90 to 180
            centers[2] = new Vector2(xMin + radius, yMin + radius); // bottom left, 180 to 270
            centers[3] = new Vector2(xMax - radius, yMin + radius); // bottom right, 270 to 360
            if (radius > 0f)
            {
                AddCornerFill(vh, new Vector2(xMax, yMax), centers[0], radius, 0f, dim);
                AddCornerFill(vh, new Vector2(xMin, yMax), centers[1], radius, 90f, dim);
                AddCornerFill(vh, new Vector2(xMin, yMin), centers[2], radius, 180f, dim);
                AddCornerFill(vh, new Vector2(xMax, yMin), centers[3], radius, 270f, dim);
            }

            // Frame just outside the hole, added last so it draws over the dim.
            if (outlineWidth <= 0f || outlineColor.a <= 0f) return;
            float w = outlineWidth;
            Color32 frame = outlineColor;
            AddQuad(vh, xMin + radius, yMax, xMax - radius, yMax + w, frame); // top
            AddQuad(vh, xMin + radius, yMin - w, xMax - radius, yMin, frame); // bottom
            AddQuad(vh, xMin - w, yMin + radius, xMin, yMax - radius, frame); // left
            AddQuad(vh, xMax, yMin + radius, xMax + w, yMax - radius, frame); // right
            for (int c = 0; c < 4; c++) AddCornerRing(vh, centers[c], radius, radius + w, c * 90f, frame);
        }

        // Triangle fan from the hole's corner point to its quarter arc: the part of the corner left outside the curve.
        private static void AddCornerFill(VertexHelper vh, Vector2 corner, Vector2 center, float radius, float startAngle, Color32 c)
        {
            int start = vh.currentVertCount;
            vh.AddVert(corner, c, Vector4.zero);
            for (int i = 0; i <= CornerSegments; i++)
            {
                vh.AddVert(center + ArcDirection(startAngle, i) * radius, c, Vector4.zero);
            }
            for (int i = 0; i < CornerSegments; i++)
            {
                vh.AddTriangle(start, start + 1 + i, start + 2 + i);
            }
        }

        // Quarter ring between two radii, for the rounded corners of the frame.
        private static void AddCornerRing(VertexHelper vh, Vector2 center, float inner, float outer, float startAngle, Color32 c)
        {
            int start = vh.currentVertCount;
            for (int i = 0; i <= CornerSegments; i++)
            {
                Vector2 dir = ArcDirection(startAngle, i);
                vh.AddVert(center + dir * inner, c, Vector4.zero);
                vh.AddVert(center + dir * outer, c, Vector4.zero);
            }
            for (int i = 0; i < CornerSegments; i++)
            {
                int v = start + i * 2;
                vh.AddTriangle(v, v + 1, v + 3);
                vh.AddTriangle(v + 3, v + 2, v);
            }
        }

        private static Vector2 ArcDirection(float startAngle, int segment)
        {
            float angle = (startAngle + 90f * segment / CornerSegments) * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
        }

        private static void AddQuad(VertexHelper vh, float xMin, float yMin, float xMax, float yMax, Color32 c)
        {
            if (xMax <= xMin || yMax <= yMin) return;

            int start = vh.currentVertCount;
            vh.AddVert(new Vector3(xMin, yMin), c, Vector4.zero);
            vh.AddVert(new Vector3(xMin, yMax), c, Vector4.zero);
            vh.AddVert(new Vector3(xMax, yMax), c, Vector4.zero);
            vh.AddVert(new Vector3(xMax, yMin), c, Vector4.zero);
            vh.AddTriangle(start, start + 1, start + 2);
            vh.AddTriangle(start + 2, start + 3, start);
        }

        /// <summary>
        /// Without <see cref="Dim"/>, every ray goes through. Inside the hole, the ray goes through only when
        /// <see cref="PassThroughHole"/> is set.
        /// </summary>
        public bool IsRaycastLocationValid(Vector2 screenPoint, Camera eventCamera)
        {
            if (!_dim) return false;
            if (!_hasHole || !PassThroughHole) return true;
            return !IsInHole(screenPoint, eventCamera);
        }

        /// <summary>True if <paramref name="screenPoint"/> lies inside the current hole.</summary>
        public bool ContainsScreenPoint(Vector2 screenPoint, Camera eventCamera)
        {
            return _hasHole && IsInHole(screenPoint, eventCamera);
        }

        /// <summary>Raises <see cref="HoleClicked"/> for a click inside the hole; clicks elsewhere are swallowed.</summary>
        public void OnPointerClick(PointerEventData eventData)
        {
            if (_hasHole && IsInHole(eventData.position, eventData.pressEventCamera))
            {
                HoleClicked?.Invoke();
            }
        }

        private bool IsInHole(Vector2 screenPoint, Camera eventCamera)
        {
            return RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, screenPoint, eventCamera, out Vector2 local)
                   && _hole.Contains(local);
        }
    }
}
