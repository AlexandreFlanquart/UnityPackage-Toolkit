using System;
using UnityEngine;

namespace MyUnityPackage.Toolkit
{
    /// <summary>
    /// One voice line recorded in several languages. <see cref="VoiceManager"/> plays the clip
    /// matching <see cref="ToolkitLocalization.CurrentLanguage"/>, or the first entry when the game sets no language.
    /// </summary>
    [CreateAssetMenu(fileName = "VoiceLineSO", menuName = "MyUnityPackage/Audio/VoiceLine")]
    public class VoiceLineSO : ScriptableObject
    {
        [Serializable]
        public struct LocalizedClip
        {
            [Tooltip("Language code, e.g. \"fr\" or \"en\". \"fr\" also matches regional codes such as \"fr-FR\".")]
            [SerializeField] private string languageCode;
            [Tooltip("Recording of this line in that language.")]
            [SerializeField] private AudioClip clip;

            public string LanguageCode => languageCode;
            public AudioClip Clip => clip;
        }

        [Tooltip("One entry per language. The first entry is the fallback when the current language has no recording.")]
        [SerializeField] private LocalizedClip[] clips;

        /// <summary>Returns the clip for the current language, the first entry as fallback, or null if empty.</summary>
        public AudioClip GetClip()
        {
            if (clips == null || clips.Length == 0) return null;

            string languageCode = ToolkitLocalization.CurrentLanguage;
            if (string.IsNullOrEmpty(languageCode)) return clips[0].Clip;

            foreach (var entry in clips)
            {
                if (entry.Clip != null && !string.IsNullOrEmpty(entry.LanguageCode)
                    && languageCode.StartsWith(entry.LanguageCode, StringComparison.OrdinalIgnoreCase))
                {
                    return entry.Clip;
                }
            }
            MUPLogger.Warning($"VoiceLineSO '{name}': no clip for language '{languageCode}', playing '{clips[0].LanguageCode}'.", this);
            return clips[0].Clip;
        }
    }
}
