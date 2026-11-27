using NUnit.Framework;
using UnityEngine;

namespace MyUnityPackage.Toolkit.Tests
{
    public class TutorialLayoutTests
    {
        private static readonly Rect Bounds = Rect.MinMaxRect(-500f, -300f, 500f, 300f);
        private static readonly Vector2 BubbleSize = new Vector2(200f, 100f);
        private const float Spacing = 10f;

        [Test]
        public void ForcedSide_PlacesBubbleNextToHole()
        {
            Rect hole = new Rect(-50f, -25f, 100f, 50f);

            Assert.AreEqual(new Vector2(0f, 25f + Spacing + 50f), Center(hole, TutorialBubbleSide.Top));
            Assert.AreEqual(new Vector2(0f, -25f - Spacing - 50f), Center(hole, TutorialBubbleSide.Bottom));
            Assert.AreEqual(new Vector2(-50f - Spacing - 100f, 0f), Center(hole, TutorialBubbleSide.Left));
            Assert.AreEqual(new Vector2(50f + Spacing + 100f, 0f), Center(hole, TutorialBubbleSide.Right));
        }

        [Test]
        public void Auto_HoleAtTop_GoesBelow()
        {
            Rect hole = new Rect(-50f, 200f, 100f, 80f);
            Assert.AreEqual(TutorialBubbleSide.Bottom, Resolve(hole));
        }

        [Test]
        public void Auto_HoleAtBottom_GoesAbove()
        {
            Rect hole = new Rect(-50f, -280f, 100f, 80f);
            Assert.AreEqual(TutorialBubbleSide.Top, Resolve(hole));
        }

        [Test]
        public void Auto_TallHoleOnLeft_GoesRight()
        {
            Rect hole = Rect.MinMaxRect(-480f, -280f, -400f, 280f);
            Assert.AreEqual(TutorialBubbleSide.Right, Resolve(hole));
        }

        [Test]
        public void Auto_TallHoleOnRight_GoesLeft()
        {
            Rect hole = Rect.MinMaxRect(400f, -280f, 480f, 280f);
            Assert.AreEqual(TutorialBubbleSide.Left, Resolve(hole));
        }

        [Test]
        public void Auto_Tie_PrefersBottom()
        {
            // Bubble 300x100 around a centered hole: 185 units of margin on every side.
            Rect hole = new Rect(-5f, -5f, 10f, 10f);
            Vector2 bubble = new Vector2(300f, 100f);

            TutorialBubbleSide side = TutorialLayout.ResolveSide(hole, bubble, Bounds, Spacing, TutorialBubbleSide.Auto);

            Assert.AreEqual(TutorialBubbleSide.Bottom, side);
        }

        [Test]
        public void HoleInCorner_BubbleStaysInsideBounds()
        {
            Rect hole = Rect.MinMaxRect(420f, 220f, 490f, 290f);

            Vector2 center = Center(hole, TutorialBubbleSide.Bottom);

            Assert.AreEqual(Bounds.xMax - BubbleSize.x * 0.5f, center.x);
            Assert.AreEqual(220f - Spacing - BubbleSize.y * 0.5f, center.y);
        }

        [Test]
        public void ForcedSideWithoutRoom_IsClampedInsideBounds()
        {
            Rect hole = Rect.MinMaxRect(-50f, 250f, 50f, 290f);

            Vector2 center = Center(hole, TutorialBubbleSide.Top);

            Assert.AreEqual(Bounds.yMax - BubbleSize.y * 0.5f, center.y);
        }

        [Test]
        public void BubbleLargerThanBounds_IsCentered()
        {
            Rect hole = new Rect(100f, 100f, 50f, 50f);
            Vector2 hugeBubble = new Vector2(2000f, 1000f);

            Vector2 center = TutorialLayout.ComputeBubbleCenter(hole, hugeBubble, Bounds, Spacing, TutorialBubbleSide.Bottom);

            Assert.AreEqual(Bounds.center, center);
        }

        private static Vector2 Center(Rect hole, TutorialBubbleSide side) =>
            TutorialLayout.ComputeBubbleCenter(hole, BubbleSize, Bounds, Spacing, side);

        private static TutorialBubbleSide Resolve(Rect hole) =>
            TutorialLayout.ResolveSide(hole, BubbleSize, Bounds, Spacing, TutorialBubbleSide.Auto);
    }
}
