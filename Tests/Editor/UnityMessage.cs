using System.Reflection;
using UnityEngine;

namespace MyUnityPackage.Toolkit.Tests
{
    /// <summary>Calls a private Unity message (Awake, LateUpdate...), which EditMode tests never receive.</summary>
    internal static class UnityMessage
    {
        public static void Send(MonoBehaviour target, string message, params object[] args)
        {
            target.GetType().GetMethod(message, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(target, args);
        }
    }
}
