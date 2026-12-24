using System;
using UnityEngine;

namespace MyUnityPackage.Toolkit
{
    /// <summary>What makes a <see cref="TutorialStep"/> advance.</summary>
    public enum TutorialAdvance
    {
        /// <summary>The bubble's Next button (or a click inside the hole).</summary>
        NextButton,
        /// <summary>A tap on the target, which goes through the hole and reaches it (UI Button or world object).</summary>
        TapTarget,
        /// <summary>A tap anywhere outside the bubble, which reaches the game (e.g. "tap the map to move").</summary>
        TapAnywhere
    }

    /// <summary>One step of a <see cref="TutorialSequence"/>: an element to highlight and the text explaining it.</summary>
    [Serializable]
    public class TutorialStep
    {
        [Tooltip("Element to highlight: a UI RectTransform, or a world Transform (its Renderer or Collider2D bounds " +
                 "are projected by the manager's world camera). Empty = centered bubble without a hole. " +
                 "An inactive target skips the step.")]
        [SerializeField] private Transform target;

        [Tooltip("Text shown in the bubble (used when no localization term is set or its translation is unknown).")]
        [SerializeField, TextArea(2, 5)] private string text;

        [Tooltip("Optional localization term, translated by the game through ToolkitLocalization. Overrides the text when it is known.")]
        [SerializeField] private string localizationTerm;

        [Tooltip("Optional voice line read by the speaker button (or automatically if the manager says so).")]
        [SerializeField] private VoiceLineSO voice;

        [Tooltip("Side of the target where the bubble goes. Auto = the side with the most free space.")]
        [SerializeField] private TutorialBubbleSide bubbleSide = TutorialBubbleSide.Auto;

        [Tooltip("Extra space around the target inside the hole, in canvas units.")]
        [SerializeField, Min(0f)] private float padding = 12f;

        [Tooltip("NextButton: the bubble's Next button. TapTarget: the tap goes through the hole to the target " +
                 "(its Button, or a world object) and advances the step. TapAnywhere: any tap outside the bubble " +
                 "reaches the game and advances the step (needs Dim Screen off).")]
        [SerializeField] private TutorialAdvance advanceOn = TutorialAdvance.NextButton;

        [Tooltip("Dims the screen and blocks every tap outside the hole. Off = nothing is dimmed or blocked " +
                 "(e.g. a 'tap the map' step); the target still places the bubble and the hand.")]
        [SerializeField] private bool dimScreen = true;

        [Tooltip("Shows the animated tapping hand on the target's center.")]
        [SerializeField] private bool showHand;

        [Tooltip("Offset of the hand from the target's center, in canvas units (e.g. in front of a character).")]
        [SerializeField] private Vector2 handOffset;

        /// <summary>Element to highlight (UI RectTransform or world Transform), or null for a centered bubble without a hole.</summary>
        public Transform Target => target;
        /// <summary>Raw text of the bubble.</summary>
        public string Text => text;
        /// <summary>Optional localization term overriding <see cref="Text"/>.</summary>
        public string LocalizationTerm => localizationTerm;
        /// <summary>Optional voice line of the step.</summary>
        public VoiceLineSO Voice => voice;
        /// <summary>Side of the target where the bubble goes.</summary>
        public TutorialBubbleSide BubbleSide => bubbleSide;
        /// <summary>Extra space around the target inside the hole, in canvas units.</summary>
        public float Padding => padding;
        /// <summary>What makes the step advance.</summary>
        public TutorialAdvance AdvanceOn => advanceOn;
        /// <summary>True when the screen is dimmed and taps outside the hole are blocked.</summary>
        public bool DimScreen => dimScreen;
        /// <summary>True when the tapping hand is shown on the target.</summary>
        public bool ShowHand => showHand;
        /// <summary>Offset of the hand from the target's center, in canvas units.</summary>
        public Vector2 HandOffset => handOffset;
    }
}
