using UnityEngine;

namespace MyUnityPackage.Toolkit
{
    /// <summary>
    /// Abstract base for UI screens/panels. Wraps the required sibling <see cref="CanvasHelper"/> component.
    /// </summary>
    [RequireComponent(typeof(CanvasHelper))]
    public abstract class UI_Base : MonoBehaviour
    {
        private CanvasHelper canvasHelper = default;

        // Fetched on demand: another script can call Show() before this Awake (ServiceLocator finds the screen
        // through its scene search), and a subclass may override Awake without calling base.Awake().
        private CanvasHelper Helper => canvasHelper != null ? canvasHelper : canvasHelper = GetComponent<CanvasHelper>();

        /// <summary>Whether this UI is currently shown.</summary>
        public bool IsVisible => Helper.IsVisible;

        /// <summary>False to refuse <see cref="UINavigator.Back"/> (e.g. a mandatory update, a loading).</summary>
        public virtual bool CanGoBack => true;

        protected virtual void Awake()
        {
            canvasHelper = GetComponent<CanvasHelper>();
        }

        protected virtual void Start()
        {
        }

        /// <summary>Shows this UI.</summary>
        public virtual void Show()
        {
            Helper.Show();
        }

        /// <summary>Hides this UI.</summary>
        public virtual void Hide()
        {
            Helper.Hide();
        }
    }
}
