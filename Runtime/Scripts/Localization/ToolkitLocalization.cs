using System;
using UnityEngine;

namespace MyUnityPackage.Toolkit
{
    /// <summary>
    /// Link between the toolkit and the game's localization (I2, Unity Localization, a table of your own...).
    /// The game sets the delegates at startup (BeforeSceneLoad or an Awake; SubsystemRegistration is too early, they are
    /// cleared there): a package cannot reference I2, which has no assembly definition.
    /// Everything is optional; without it, raw texts and the first voice clip are used.
    /// </summary>
    public static class ToolkitLocalization
    {
        /// <summary>Returns the translation of a term, or null / empty when it is unknown.</summary>
        public static Func<string, string> Translator { get; set; }

        /// <summary>Returns the current language code, e.g. "fr" or "fr-FR".</summary>
        public static Func<string> LanguageGetter { get; set; }

        /// <summary>Applies a language code. Used by <see cref="SetLanguage"/>.</summary>
        public static Action<string> LanguageSetter { get; set; }

        /// <summary>Raised after <see cref="SetLanguage"/> or <see cref="NotifyLanguageChanged"/>.</summary>
        public static event Action LanguageChanged;

        /// <summary>Current language code, or null when the game set no <see cref="LanguageGetter"/>.</summary>
        public static string CurrentLanguage => LanguageGetter?.Invoke();

        // Static state survives Play mode when domain reload is disabled.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Translator = null;
            LanguageGetter = null;
            LanguageSetter = null;
            LanguageChanged = null;
        }

        /// <summary>Translation of a term, or null when the term is empty, unknown, or no <see cref="Translator"/> is set.</summary>
        public static string Translate(string term)
        {
            return string.IsNullOrEmpty(term) ? null : Translator?.Invoke(term);
        }

        /// <summary>Changes the game's language through <see cref="LanguageSetter"/>, then raises <see cref="LanguageChanged"/>.</summary>
        public static void SetLanguage(string languageCode)
        {
            if (LanguageSetter == null)
            {
                MUPLogger.Warning($"ToolkitLocalization: no LanguageSetter, language '{languageCode}' ignored.");
                return;
            }

            LanguageSetter(languageCode);
            MUPLogger.Info($"ToolkitLocalization: language set to '{languageCode}'.");
            NotifyLanguageChanged();
        }

        /// <summary>Call it when the game changes the language without <see cref="SetLanguage"/>, so the toolkit's UI follows.</summary>
        public static void NotifyLanguageChanged() => LanguageChanged?.Invoke();
    }
}
