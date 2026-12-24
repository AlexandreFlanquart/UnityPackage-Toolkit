using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace MyUnityPackage.Toolkit.Tests
{
    public class ToolkitLocalizationTests
    {
        private string _language;
        private Object _created;

        [SetUp]
        public void SetUp()
        {
            _language = "fr";
            ToolkitLocalization.Translator = term => term == "known" ? "translated" : null;
            ToolkitLocalization.LanguageGetter = () => _language;
            ToolkitLocalization.LanguageSetter = code => _language = code;
        }

        [TearDown]
        public void TearDown()
        {
            ToolkitLocalization.Translator = null;
            ToolkitLocalization.LanguageGetter = null;
            ToolkitLocalization.LanguageSetter = null;
            Object.DestroyImmediate(_created);
        }

        [Test]
        public void Translate_ReturnsTheGameTranslation_OrNull()
        {
            Assert.AreEqual("translated", ToolkitLocalization.Translate("known"));
            Assert.IsNull(ToolkitLocalization.Translate("unknown"));
            Assert.IsNull(ToolkitLocalization.Translate(""));

            ToolkitLocalization.Translator = null;
            Assert.IsNull(ToolkitLocalization.Translate("known"));
        }

        [Test]
        public void VoiceLine_PlaysTheClipOfTheCurrentLanguage()
        {
            VoiceLineSO line = CreateVoiceLine("en", "fr");

            _language = "fr-FR";
            Assert.AreEqual("fr", line.GetClip().name);
            _language = "en";
            Assert.AreEqual("en", line.GetClip().name);
        }

        [Test]
        public void VoiceLine_UnknownOrNoLanguage_PlaysTheFirstClip()
        {
            VoiceLineSO line = CreateVoiceLine("en", "fr");

            _language = "de";
            LogAssert.Expect(LogType.Warning, new Regex("no clip for language 'de'"));
            Assert.AreEqual("en", line.GetClip().name);
            ToolkitLocalization.LanguageGetter = null;
            Assert.AreEqual("en", line.GetClip().name);
        }

        [Test]
        public void LanguageSwitcher_RegionalOrUnknownLanguage_KeepsAValidToggle()
        {
            LanguageSwitcher switcher = CreateSwitcher(out Toggle french, out Toggle english);
            _language = "fr-FR";
            switcher.Refresh();
            Assert.IsTrue(french.isOn);
            Assert.IsFalse(english.isOn);

            _language = "de";
            switcher.Refresh();
            Assert.IsTrue(french.isOn);
            Assert.AreEqual("de", _language);
        }

        [Test]
        public void LanguageSwitcher_FollowsAndChangesTheLanguage()
        {
            LanguageSwitcher switcher = CreateSwitcher(out Toggle french, out Toggle english);
            UnityMessage.Send(switcher, "Awake");
            UnityMessage.Send(switcher, "OnEnable");
            Assert.IsTrue(french.isOn);
            Assert.IsFalse(english.isOn);

            english.isOn = true;
            Assert.AreEqual("en", _language);
            Assert.IsFalse(french.isOn);

            _language = "fr";
            ToolkitLocalization.NotifyLanguageChanged();
            Assert.IsTrue(french.isOn);
            UnityMessage.Send(switcher, "OnDisable");
        }

        private VoiceLineSO CreateVoiceLine(params string[] codes)
        {
            var line = ScriptableObject.CreateInstance<VoiceLineSO>();
            _created = line;
            var serialized = new SerializedObject(line);
            SerializedProperty clips = serialized.FindProperty("clips");
            clips.arraySize = codes.Length;
            for (int i = 0; i < codes.Length; i++)
            {
                SerializedProperty clip = clips.GetArrayElementAtIndex(i);
                clip.FindPropertyRelative("languageCode").stringValue = codes[i];
                clip.FindPropertyRelative("clip").objectReferenceValue = AudioClip.Create(codes[i], 1, 1, 44100, false);
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return line;
        }

        private LanguageSwitcher CreateSwitcher(out Toggle french, out Toggle english)
        {
            var root = new GameObject("settings", typeof(LanguageSwitcher));
            _created = root;
            french = CreateToggle(root, "fr");
            english = CreateToggle(root, "en");
            var switcher = root.GetComponent<LanguageSwitcher>();
            var serialized = new SerializedObject(switcher);
            SerializedProperty toggles = serialized.FindProperty("toggles");
            toggles.arraySize = 2;
            toggles.GetArrayElementAtIndex(0).objectReferenceValue = french;
            toggles.GetArrayElementAtIndex(1).objectReferenceValue = english;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return switcher;
        }

        private static Toggle CreateToggle(GameObject root, string toggleName)
        {
            var toggle = new GameObject(toggleName, typeof(RectTransform), typeof(Toggle)).GetComponent<Toggle>();
            toggle.transform.SetParent(root.transform, false);
            toggle.SetIsOnWithoutNotify(false);
            return toggle;
        }
    }
}
