using UnityEngine;

namespace MyUnityPackage.Toolkit
{
    /// <summary>
    /// Sample: persists the seen tutorials in PlayerPrefs. A real game saves them wherever it saves
    /// its progress (Firestore, server...): restore with SetSeen, save on SeenChanged.
    /// </summary>
    public class TutorialSaveExample : MonoBehaviour
    {
        private const string PrefsKey = "TutorialSample.Seen";
        private const char Separator = '|';

        private TutorialManager _manager;

        private void Start()
        {
            _manager = ServiceLocator.GetService<TutorialManager>();
            string saved = PlayerPrefs.GetString(PrefsKey, string.Empty);
            _manager.SetSeen(saved.Split(Separator, System.StringSplitOptions.RemoveEmptyEntries));
            _manager.SeenChanged += Save;
        }

        private void OnDestroy()
        {
            if (_manager != null) _manager.SeenChanged -= Save;
        }

        /// <summary>Forgets every seen tutorial (wired to the sample's Reset button).</summary>
        public void ResetTutorials()
        {
            _manager.ResetSeen();
        }

        private void Save()
        {
            PlayerPrefs.SetString(PrefsKey, string.Join(Separator, _manager.Seen));
            PlayerPrefs.Save();
        }
    }
}
