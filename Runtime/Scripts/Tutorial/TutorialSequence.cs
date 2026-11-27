using System.Collections.Generic;
using UnityEngine;

namespace MyUnityPackage.Toolkit
{
    /// <summary>
    /// Spotlight tutorial of a screen: highlights its elements one by one with an explanation bubble.
    /// Put it on the screen root, fill the steps, then tick <c>playOnFirstEnable</c> or call
    /// <see cref="Play"/> / <see cref="Replay"/> from a button. Played by the scene's <see cref="TutorialManager"/>.
    /// </summary>
    public class TutorialSequence : MonoBehaviour
    {
        [Tooltip("Stable id stored in the 'seen' list. Never change it once shipped. Empty = GameObject name.")]
        [SerializeField] private string id;

        [Tooltip("Plays the tutorial when this screen is enabled, unless it was already seen.")]
        [SerializeField] private bool playOnFirstEnable = true;

        [Tooltip("Steps in order.")]
        [SerializeField] private List<TutorialStep> steps = new List<TutorialStep>();

        /// <summary>Id stored in the 'seen' list.</summary>
        public string Id => string.IsNullOrEmpty(id) ? name : id;

        /// <summary>Steps in order.</summary>
        public IReadOnlyList<TutorialStep> Steps => steps;

        private void OnEnable()
        {
            if (playOnFirstEnable) Play();
        }

        /// <summary>Queues the tutorial unless it was already seen.</summary>
        public void Play()
        {
            Request(false);
        }

        /// <summary>Queues the tutorial even if it was already seen (e.g. from an info button).</summary>
        public void Replay()
        {
            Request(true);
        }

        private void Request(bool force)
        {
            var manager = ServiceLocator.GetService<TutorialManager>();
            if (manager == null)
            {
                MUPLogger.Warning($"TutorialSequence '{Id}': no TutorialManager in the scene, add the TutorialCanvas prefab.", this);
                return;
            }
            manager.Play(this, force);
        }
    }
}
