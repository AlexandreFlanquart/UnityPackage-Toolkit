# SceneLoader

[`SceneLoader`](../Runtime/Scripts/Utils/SceneLoader.cs) loads and unloads scenes additively. The scenes must be in the Build Settings.

- **Inspector**: `Scene To Load` is loaded on `Start`; `Active Scene` (optional) becomes the active scene afterwards.
- **Code**:

```csharp
loader.OnLoadingEvent += HideLoadingScreen;               // raised after each request
loader.LoadSceneList(new[] { "Level2" }, new[] { "Level1" }, activeScene: "Level2");
progressBar.value = loader.Progress;                      // each frame, 0 to 1
```

Rules:
- Requests run one after the other, in the order they were made. Scenes are unloaded first, then loaded.
- A scene to unload that is not loaded, or an active scene that is not loaded, logs a warning and the request goes on.
- The active scene gives its lighting settings and receives the objects created at runtime.
- Disabling the component drops the request in progress; the waiting ones start again when it is enabled.
