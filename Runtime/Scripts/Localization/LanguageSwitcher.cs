using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace MyUnityPackage.Toolkit
{
    /// <summary>
    /// Language choice of a settings screen: one toggle per language, synced with <see cref="ToolkitLocalization"/>.
    /// The game must set its <c>LanguageGetter</c> and <c>LanguageSetter</c>.
    /// </summary>
    public class LanguageSwitcher : MonoBehaviour
    {
        [Tooltip("One toggle per language, usually in the same ToggleGroup. Leave one ticked: a group with none ticked " +
                 "ticks its first toggle, which changes the language.")]
        [SerializeField] private Toggle[] toggles = Array.Empty<Toggle>();
        [Tooltip("Language code of each toggle, in the same order, e.g. \"fr\" or \"en\". \"fr\" also matches regional codes such as \"fr-FR\". Empty = the toggle's GameObject name.")]
        [SerializeField] private string[] languages = Array.Empty<string>();

        private UnityAction<bool>[] _toggleListeners;

        private void Awake()
        {
            _toggleListeners = new UnityAction<bool>[toggles.Length];
            for (int i = 0; i < toggles.Length; i++)
            {
                int index = i;
                _toggleListeners[i] = isOn => { if (isOn) SetLanguage(GetLanguage(index)); };
                toggles[i].onValueChanged.AddListener(_toggleListeners[i]);
            }
        }

        private void OnEnable()
        {
            ToolkitLocalization.LanguageChanged += Refresh;
            Refresh();
        }

        // The game may set the LanguageGetter in an Awake that runs after this OnEnable.
        private void Start() => Refresh();

        private void OnDisable()
        {
            ToolkitLocalization.LanguageChanged -= Refresh;
        }

        private void OnDestroy()
        {
            if (_toggleListeners == null) return;
            for (int i = 0; i < _toggleListeners.Length; i++)
            {
                if (toggles[i] != null) toggles[i].onValueChanged.RemoveListener(_toggleListeners[i]);
            }
        }

        /// <summary>Changes the game's language (language code, e.g. "fr"). Can be wired to a UnityEvent.</summary>
        public void SetLanguage(string languageCode)
        {
            ToolkitLocalization.SetLanguage(languageCode);
        }

        /// <summary>Ticks the toggle of the current language. Changes nothing when no toggle matches it.</summary>
        public void Refresh()
        {
            string current = ToolkitLocalization.CurrentLanguage;
            if (string.IsNullOrEmpty(current)) return;

            // With every toggle off, their ToggleGroup would tick the first one and change the language.
            int selected = FindToggle(current);
            if (selected < 0) return;

            for (int i = 0; i < toggles.Length; i++) toggles[i].SetIsOnWithoutNotify(i == selected);
        }

        // The exact code first ("zh-TW"), then a toggle covering its regions ("fr" for "fr-FR").
        private int FindToggle(string languageCode)
        {
            int regional = -1;
            for (int i = 0; i < toggles.Length; i++)
            {
                string language = GetLanguage(i);
                if (string.Equals(languageCode, language, StringComparison.OrdinalIgnoreCase)) return i;
                if (regional < 0 && languageCode.StartsWith(language + "-", StringComparison.OrdinalIgnoreCase)) regional = i;
            }
            return regional;
        }

        private string GetLanguage(int index)
        {
            return index < languages.Length && !string.IsNullOrEmpty(languages[index]) ? languages[index] : toggles[index].name;
        }
    }
}
