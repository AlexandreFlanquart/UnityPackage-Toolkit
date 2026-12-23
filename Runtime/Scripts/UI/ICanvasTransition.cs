using System;

namespace MyUnityPackage.Toolkit
{
    /// <summary>
    /// Animates the show/hide of a <see cref="CanvasHelper"/> on the same GameObject. Implemented outside the Toolkit
    /// (e.g. <c>UIPanelTransition</c> of the VisualEffect package), which must not depend on an effects library.
    /// </summary>
    public interface ICanvasTransition
    {
        /// <summary>Plays the show animation. The canvas is already enabled.</summary>
        void PlayShow();

        /// <summary>
        /// Plays the hide animation, then calls <paramref name="onHidden"/> so the canvas can be disabled.
        /// Not called when a <see cref="PlayShow"/> takes over before the end.
        /// </summary>
        void PlayHide(Action onHidden);

        /// <summary>Applies the shown or hidden state without animation.</summary>
        void SetImmediate(bool shown);
    }
}
