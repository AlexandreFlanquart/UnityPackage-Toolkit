using UnityEngine;

namespace MyUnityPackage.Toolkit
{
    /// <summary>Side of the highlighted element where the tutorial bubble is placed.</summary>
    public enum TutorialBubbleSide
    {
        /// <summary>The side with the most free space for the bubble.</summary>
        Auto = 0,
        Top = 1,
        Bottom = 2,
        Left = 3,
        Right = 4,
    }

    /// <summary>
    /// Pure placement logic of the tutorial bubble around a highlighted rect. Every rect is expressed in the
    /// same 2D space (the bubble parent's local space), y pointing up.
    /// </summary>
    public static class TutorialLayout
    {
        /// <summary>
        /// Returns <paramref name="side"/>, or for <see cref="TutorialBubbleSide.Auto"/> the side where the bubble
        /// keeps the largest margin once placed (ties: Bottom, Top, Right, Left).
        /// </summary>
        public static TutorialBubbleSide ResolveSide(Rect hole, Vector2 bubbleSize, Rect bounds, float spacing, TutorialBubbleSide side)
        {
            if (side != TutorialBubbleSide.Auto) return side;

            float bottom = hole.yMin - bounds.yMin - spacing - bubbleSize.y;
            float top = bounds.yMax - hole.yMax - spacing - bubbleSize.y;
            float right = bounds.xMax - hole.xMax - spacing - bubbleSize.x;
            float left = hole.xMin - bounds.xMin - spacing - bubbleSize.x;

            TutorialBubbleSide best = TutorialBubbleSide.Bottom;
            float bestMargin = bottom;
            if (top > bestMargin) { best = TutorialBubbleSide.Top; bestMargin = top; }
            if (right > bestMargin) { best = TutorialBubbleSide.Right; bestMargin = right; }
            if (left > bestMargin) { best = TutorialBubbleSide.Left; }
            return best;
        }

        /// <summary>
        /// Center of a bubble of <paramref name="bubbleSize"/> placed next to <paramref name="hole"/> on
        /// <paramref name="side"/>, <paramref name="spacing"/> away from it, then clamped inside <paramref name="bounds"/>.
        /// A bubble larger than the bounds is centered on them.
        /// </summary>
        public static Vector2 ComputeBubbleCenter(Rect hole, Vector2 bubbleSize, Rect bounds, float spacing, TutorialBubbleSide side)
        {
            Vector2 center = hole.center;
            switch (ResolveSide(hole, bubbleSize, bounds, spacing, side))
            {
                case TutorialBubbleSide.Top:
                    center.y = hole.yMax + spacing + bubbleSize.y * 0.5f;
                    break;
                case TutorialBubbleSide.Bottom:
                    center.y = hole.yMin - spacing - bubbleSize.y * 0.5f;
                    break;
                case TutorialBubbleSide.Left:
                    center.x = hole.xMin - spacing - bubbleSize.x * 0.5f;
                    break;
                case TutorialBubbleSide.Right:
                    center.x = hole.xMax + spacing + bubbleSize.x * 0.5f;
                    break;
            }

            center.x = ClampCenter(center.x, bubbleSize.x, bounds.xMin, bounds.xMax);
            center.y = ClampCenter(center.y, bubbleSize.y, bounds.yMin, bounds.yMax);
            return center;
        }

        private static float ClampCenter(float center, float size, float min, float max)
        {
            float half = size * 0.5f;
            if (max - min <= size) return (min + max) * 0.5f;
            return Mathf.Clamp(center, min + half, max - half);
        }
    }
}
