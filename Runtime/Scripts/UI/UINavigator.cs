using System;
using System.Collections.Generic;
using UnityEngine;

namespace MyUnityPackage.Toolkit
{
    /// <summary>
    /// Optional stack of <see cref="UI_Base"/> screens: opens a screen over the previous one and goes back to it,
    /// from a button, the Android back button or Escape. A screen shown with <see cref="UI_Base.Show"/> alone stays out of it.
    /// </summary>
    [DisallowMultipleComponent]
    public class UINavigator : MonoBehaviour
    {
        [Tooltip("Calls Back() on the Android back button and on Escape.")]
        [SerializeField] private bool handleBackButton = true;

        private class Entry
        {
            public UI_Base screen;
            public CanvasHelper canvas;
            public Action onHidden;
            public bool isOverlay;
            public bool isShown; // state asked by the navigator, not the one of the canvas
        }

        private readonly List<Entry> _stack = new List<Entry>(); // last = top
        private bool _isRefreshing;
        private bool _refreshAgain;

        /// <summary>Raised by <see cref="Back"/> on the first screen of the stack, which never closes (e.g. ask to quit).</summary>
        public event Action BackAtRoot;

        /// <summary>Screen on top of the stack, or null.</summary>
        public UI_Base Current
        {
            get
            {
                for (int i = _stack.Count - 1; i >= 0; i--)
                {
                    if (_stack[i].screen != null) return _stack[i].screen;
                }
                return null;
            }
        }

        private void Awake()
        {
            ServiceLocator.AddService<UINavigator>(gameObject, true);
        }

        private void OnDestroy()
        {
            for (int i = _stack.Count - 1; i >= 0; i--) RemoveAt(i);
            ServiceLocator.RemoveService<UINavigator>(this);
        }

        private void Update()
        {
            // A screen unloaded with its scene raises nothing: the one below must come back.
            if (RemoveDestroyed()) Refresh();
            if (handleBackButton && WasBackPressed()) Back();
        }

        /// <summary>
        /// Opens a screen in place of the current one, which comes back with <see cref="Back"/>.
        /// A screen already in the stack is returned to: the ones above it are closed.
        /// </summary>
        public void Open(UI_Base screen) => Open(screen, false);

        /// <summary>Opens a popup: the screens below stay shown.</summary>
        public void OpenOverlay(UI_Base screen) => Open(screen, true);

        /// <summary>
        /// Closes the current screen and shows the previous one again. Does nothing when the screen refuses
        /// (<see cref="UI_Base.CanGoBack"/>). On the first screen, raises <see cref="BackAtRoot"/> instead.
        /// </summary>
        public void Back()
        {
            if (RemoveDestroyed())
            {
                Refresh(); // the destroyed screen was the one to leave
                return;
            }
            if (_stack.Count == 0) return;

            Entry top = _stack[_stack.Count - 1];
            if (!top.screen.CanGoBack) return;

            if (_stack.Count == 1)
            {
                BackAtRoot?.Invoke();
                return;
            }

            MUPLogger.Info($"UINavigator: back from '{top.screen.name}'.", this);
            Close(_stack.Count - 1);
            Refresh();
        }

        private void Open(UI_Base screen, bool isOverlay)
        {
            if (screen == null)
            {
                MUPLogger.Warning("UINavigator: Open called with a null screen.", this);
                return;
            }

            MUPLogger.Info($"UINavigator: open '{screen.name}'{(isOverlay ? " as an overlay" : "")}.", this);
            RemoveDestroyed();

            int index = _stack.FindIndex(e => e.screen == screen);
            if (index >= 0)
            {
                while (_stack.Count - 1 > index) Close(_stack.Count - 1);
            }
            else
            {
                Push(screen, isOverlay);
            }
            Refresh();
        }

        private void Push(UI_Base screen, bool isOverlay)
        {
            var entry = new Entry { screen = screen, canvas = screen.GetComponent<CanvasHelper>(), isOverlay = isOverlay };
            entry.onHidden = () => OnScreenHidden(entry);
            entry.canvas.Hidden += entry.onHidden;
            _stack.Add(entry);
        }

        private void Close(int index)
        {
            Entry entry = _stack[index];
            RemoveAt(index);
            if (entry.isShown) entry.screen.Hide();
        }

        private void RemoveAt(int index)
        {
            Entry entry = _stack[index];
            _stack.RemoveAt(index);
            entry.canvas.Hidden -= entry.onHidden;
        }

        // Screens destroyed with their scene.
        private bool RemoveDestroyed()
        {
            int count = _stack.Count;
            for (int i = count - 1; i >= 0; i--)
            {
                if (_stack[i].screen == null) RemoveAt(i);
            }
            return _stack.Count < count;
        }

        // The screen closed itself (its own close button calls Hide): it leaves the stack. A hide asked by the
        // navigator is ignored, even when it ends later.
        private void OnScreenHidden(Entry entry)
        {
            if (!entry.isShown) return;

            int index = _stack.IndexOf(entry);
            if (index < 0) return; // another Hidden listener already called Back
            RemoveAt(index);
            Refresh();
        }

        // Shown: the top screen, and the ones below as long as only overlays cover them.
        // A screen can open or close another one while being shown: start over with the new stack.
        private void Refresh()
        {
            _refreshAgain = true;
            if (_isRefreshing) return;

            _isRefreshing = true;
            try
            {
                while (_refreshAgain)
                {
                    _refreshAgain = false;
                    bool isShown = true;
                    for (int i = _stack.Count - 1; i >= 0 && !_refreshAgain; i--)
                    {
                        Entry entry = _stack[i];
                        bool coversBelow = !entry.isOverlay;
                        SetShown(entry, isShown);
                        if (coversBelow) isShown = false;
                    }
                }
            }
            finally
            {
                _isRefreshing = false;
            }
        }

        private static void SetShown(Entry entry, bool isShown)
        {
            if (entry.isShown == isShown || entry.screen == null) return;

            entry.isShown = isShown;
            if (isShown) entry.screen.Show();
            else entry.screen.Hide();
        }

        private static bool WasBackPressed()
        {
#if MUP_INPUTSYSTEM && ENABLE_INPUT_SYSTEM
            // Android reports its back button as Escape.
            UnityEngine.InputSystem.Keyboard keyboard = UnityEngine.InputSystem.Keyboard.current;
            return keyboard != null && keyboard.escapeKey.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.Escape);
#else
            return false;
#endif
        }
    }
}
