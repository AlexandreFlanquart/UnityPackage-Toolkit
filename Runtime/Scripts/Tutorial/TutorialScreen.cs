using System;
using UnityEngine;

namespace MyUnityPackage.Toolkit
{
    /// <summary>
    /// Links a tutorial to the screen holding it: the <see cref="CanvasHelper"/> of a <see cref="UI_Base"/>, on the
    /// tutorial's GameObject or a parent. Such a screen is shown and hidden through its canvas, never by enabling its
    /// GameObject, so OnEnable alone cannot tell when it opens or closes.
    /// </summary>
    internal static class TutorialScreen
    {
        /// <summary>The screen holding this component, or null when no <see cref="CanvasHelper"/> is above it.</summary>
        public static CanvasHelper Of(Component component) =>
            component != null ? component.GetComponentInParent<CanvasHelper>(true) : null;

        /// <summary>True when the owner is active and its screen, if it has one, is shown.</summary>
        public static bool IsShown(MonoBehaviour owner, CanvasHelper screen) =>
            owner != null && owner.isActiveAndEnabled && (screen == null || screen.IsVisible);

        /// <summary>Calls <paramref name="play"/> now if the screen is shown, then each time it is shown again.</summary>
        public static CanvasHelper ListenShown(MonoBehaviour owner, Action play)
        {
            CanvasHelper screen = Of(owner);
            if (screen == null)
            {
                MUPLogger.Warning($"Tutorial on '{owner.name}': Play On First Show needs a CanvasHelper (UI_Base) on it or a parent.", owner);
                return null;
            }

            screen.Shown += play;
            if (screen.IsVisible) play();
            return screen;
        }

        /// <summary>Stops listening to a screen returned by <see cref="ListenShown"/>.</summary>
        public static void StopListening(CanvasHelper screen, Action play)
        {
            if (screen != null) screen.Shown -= play;
        }
    }
}
