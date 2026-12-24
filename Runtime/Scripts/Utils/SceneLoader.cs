using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MyUnityPackage.Toolkit
{
    /// <summary>
    /// Loads/unloads a set of scenes additively. Reusable — call <see cref="LoadSceneList"/> as many times as needed:
    /// requests run one after the other, and <see cref="OnLoadingEvent"/> fires each time one of them finishes.
    /// Disabling the component drops the request in progress; the next ones resume when it is enabled again.
    /// </summary>
    public class SceneLoader : MonoBehaviour
    {
        [Tooltip("Scenes loaded additively on Start. They must be in the Build Settings.")]
        [SerializeField] private string[] sceneToLoad;
        [Tooltip("Optional. Name of the scene made active once the scenes above are loaded (its lighting is used, and new objects go into it).")]
        [SerializeField] private string activeScene;

        private struct Request
        {
            public string[] Load;
            public string[] Unload;
            public string ActiveScene;
        }

        private readonly Queue<Request> _requests = new Queue<Request>();
        private bool _isProcessing;

        /// <summary>Raised each time a requested scene load list finishes loading.</summary>
        public event Action OnLoadingEvent;

        /// <summary>Loading progress [0, 1] of the current request, 1 once it is finished. Read it each frame for a loading bar.</summary>
        public float Progress { get; private set; }

        private void OnEnable()
        {
            ProcessRequests();
        }

        private void OnDisable()
        {
            StopAllCoroutines();
            _isProcessing = false;
        }

        private void Start()
        {
            // Null when the component is added by code.
            if (sceneToLoad != null) LoadSceneList(sceneToLoad, null, activeScene);
        }

        /// <summary>
        /// Unloads <paramref name="sceneToUnLoadList"/>, then loads <paramref name="sceneToLoadList"/> additively.
        /// Safe to call repeatedly: a request waits for the previous one. Either list can be null.
        /// </summary>
        /// <param name="activeScene">Optional name of the scene made active once everything is loaded.</param>
        public void LoadSceneList(string[] sceneToLoadList, string[] sceneToUnLoadList, string activeScene = null)
        {
            var request = new Request
            {
                Load = sceneToLoadList ?? Array.Empty<string>(),
                Unload = sceneToUnLoadList ?? Array.Empty<string>(),
                ActiveScene = activeScene
            };
            MUPLogger.Info($"SceneLoader: unloading {request.Unload.Length}, loading {request.Load.Length} scene(s).");
            _requests.Enqueue(request);
            ProcessRequests();
        }

        private void ProcessRequests()
        {
            if (_isProcessing || _requests.Count == 0 || !isActiveAndEnabled) return;

            _isProcessing = true;
            StartCoroutine(ProcessRequestsRoutine());
        }

        private IEnumerator ProcessRequestsRoutine()
        {
            while (_requests.Count > 0)
            {
                Request request = _requests.Dequeue();
                Progress = 0f;

                // Unload first and wait for completion so a scene being loaded never overlaps with one still unloading.
                foreach (var sceneName in request.Unload) yield return UnloadScene(sceneName);
                for (int i = 0; i < request.Load.Length; i++) yield return LoadSceneRoutine(request.Load[i], i, request.Load.Length);

                if (!string.IsNullOrEmpty(request.ActiveScene)) SetActiveScene(request.ActiveScene);
                Progress = 1f;
                MUPLogger.Info($"SceneLoader: finished loading {request.Load.Length} scene(s).");
                RaiseLoaded();
                // A listener may have disabled this component: the coroutine must stop before taking the next request.
                yield return null;
            }
            _isProcessing = false;
        }

        private static AsyncOperation UnloadScene(string sceneName)
        {
            try
            {
                return SceneManager.UnloadSceneAsync(sceneName);
            }
            catch (ArgumentException)
            {
                MUPLogger.Warning($"SceneLoader: '{sceneName}' is not loaded, nothing to unload.");
                return null;
            }
        }

        private IEnumerator LoadSceneRoutine(string sceneName, int index, int count)
        {
            AsyncOperation asyncOp = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive);
            if (asyncOp == null)
            {
                MUPLogger.Error($"SceneLoader: LoadSceneAsync returned null for '{sceneName}' — is it added to Build Settings?");
                yield break;
            }

            while (!asyncOp.isDone)
            {
                Progress = (index + asyncOp.progress) / count;
                yield return null;
            }
        }

        private static void SetActiveScene(string sceneName)
        {
            Scene scene = SceneManager.GetSceneByName(sceneName);
            if (scene.IsValid() && scene.isLoaded) SceneManager.SetActiveScene(scene);
            else MUPLogger.Warning($"SceneLoader: '{sceneName}' is not loaded, it cannot become the active scene.");
        }

        // A listener that throws must not stop the requests still waiting.
        private void RaiseLoaded()
        {
            try
            {
                OnLoadingEvent?.Invoke();
            }
            catch (Exception exception)
            {
                MUPLogger.Exception(exception, this);
            }
        }
    }
}
