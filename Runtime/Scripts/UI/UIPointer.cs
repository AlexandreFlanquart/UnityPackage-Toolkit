using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MyUnityPackage.Toolkit
{
    /// <summary>
    /// Tells whether a screen position lies over UI, so world input (click-to-move, tutorial taps) ignores taps
    /// meant for the interface. Only <see cref="GraphicRaycaster"/> hits count: world objects reached through a
    /// Physics(2D)Raycaster do not. Safe to call from an Input System callback, unlike
    /// <c>EventSystem.IsPointerOverGameObject()</c> which reads the previous frame's state there.
    /// </summary>
    public static class UIPointer
    {
        private static readonly List<RaycastResult> Results = new List<RaycastResult>();
        private static PointerEventData _eventData;
        private static EventSystem _eventDataOwner;

        /// <summary>True if a UI Graphic with Raycast Target catches <paramref name="screenPosition"/>. False without an EventSystem.</summary>
        public static bool IsOverUI(Vector2 screenPosition)
        {
            EventSystem eventSystem = EventSystem.current;
            if (eventSystem == null) return false;

            // One PointerEventData per EventSystem, reused: no allocation per tap.
            if (_eventData == null || _eventDataOwner != eventSystem)
            {
                _eventData = new PointerEventData(eventSystem);
                _eventDataOwner = eventSystem;
            }
            _eventData.position = screenPosition;

            Results.Clear();
            eventSystem.RaycastAll(_eventData, Results);
            for (int i = 0; i < Results.Count; i++)
            {
                if (Results[i].module is GraphicRaycaster) return true;
            }
            return false;
        }
    }
}
