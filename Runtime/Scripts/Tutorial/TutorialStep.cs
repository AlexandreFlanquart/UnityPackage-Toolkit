using System;
using UnityEngine;

namespace MyUnityPackage.Toolkit
{
    /// <summary>One step of a <see cref="TutorialSequence"/>: an element to highlight and the text explaining it.</summary>
    [Serializable]
    public class TutorialStep
    {
        [Tooltip("Element to highlight. Empty = centered bubble without a hole (intro or conclusion step). " +
                 "An inactive target skips the step.")]
        [SerializeField] private RectTransform target;

        [Tooltip("Text shown in the bubble (used when no localization term is set or I2 is absent).")]
        [SerializeField, TextArea(2, 5)] private string text;

        [Tooltip("Optional I2 Localization term. Overrides the text when I2 is installed and the term exists.")]
        [SerializeField] private string localizationTerm;

        [Tooltip("Optional voice line read by the speaker button (or automatically if the manager says so).")]
        [SerializeField] private VoiceLineSO voice;

        [Tooltip("Side of the target where the bubble goes. Auto = the side with the most free space.")]
        [SerializeField] private TutorialBubbleSide bubbleSide = TutorialBubbleSide.Auto;

        [Tooltip("Extra space around the target inside the hole, in canvas units.")]
        [SerializeField, Min(0f)] private float padding = 12f;

        [Tooltip("Hides the Next button and lets the click reach the target's Button: the step advances when the " +
                 "player uses the real button. Requires a Button on the target.")]
        [SerializeField] private bool waitForTargetClick;

        /// <summary>Element to highlight, or null for a centered bubble without a hole.</summary>
        public RectTransform Target => target;
        /// <summary>Raw text of the bubble.</summary>
        public string Text => text;
        /// <summary>Optional I2 Localization term overriding <see cref="Text"/>.</summary>
        public string LocalizationTerm => localizationTerm;
        /// <summary>Optional voice line of the step.</summary>
        public VoiceLineSO Voice => voice;
        /// <summary>Side of the target where the bubble goes.</summary>
        public TutorialBubbleSide BubbleSide => bubbleSide;
        /// <summary>Extra space around the target inside the hole, in canvas units.</summary>
        public float Padding => padding;
        /// <summary>True when the step advances on a click of the target's own Button.</summary>
        public bool WaitForTargetClick => waitForTargetClick;
    }
}
