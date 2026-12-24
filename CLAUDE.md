# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Package identity

- **UPM name:** `com.myunitypackage.toolkit`
- **Namespace:** `MyUnityPackage.Toolkit`
- **Assembly:** `MyUnityPackage.Toolkit` (`Runtime/MyUnityPackage.Toolkit.asmdef`)
- **Min Unity version:** 6000.0
- **No external mandatory dependencies** — the game's localization and the Input System are optional (see below)

## Project layout

```
Runtime/Scripts/
├── Static/          ServiceLocator
├── Managers/        AudioManager*, MusicManager, SFXManager, VoiceManager,
│                    AudioFocusHandler
├── Audio/           AudioUpdater, VoiceAgent, RandomIntervalSound, OneShotSound, SoundHandle
├── UI/              CanvasHelper, ICanvasTransition, UI_Base, UINavigator, SafeAreaFitter, UIPointer*
├── Tutorial/        TutorialManager, TutorialSequence, TutorialStep, TutorialPanel,
│                    TutorialPopup, SpotlightMask, TutorialLayout*
├── ObjectPool/      MUP_ObjectPool, MUP_ObjectPoolLocator
├── Localization/    ToolkitLocalization*, LanguageSwitcher
├── Utils/           MUPLogger*, TimerHandler, SceneLoader, ProjectVersionDisplay
└── ScriptableObjects/
    ├── AudioConfig/    AudioConfigSO (mixer, default groups and volumes)
    └── Sound/          SoundSO (sound asset: variants, randomisation, limits), VoiceLineSO (localized voice line)
Runtime/Prefabs/     TutorialCanvas (default look; games restyle it through a prefab variant)
Runtime/Animations/  TutorialHandTap + TutorialHand controller (tapping hand of the prefab, unscaled time)
Runtime/Sprites/     TutorialRoundedRect (9-sliced, used by the prefab), TutorialHand (pivot on the fingertip), TutorialRipple
Tests/Editor/        EditMode tests; `UnityMessage.Send` calls Awake / LateUpdate..., which EditMode never runs
Samples~/Scripts/    Usage examples — do not treat as authoritative architecture
Docs/                Human-readable docs per system
```

`*` = static class

## Core patterns

### ServiceLocator
Every MonoBehaviour service registers itself in `Awake` and unregisters in `OnDestroy`:
```csharp
void Awake() => ServiceLocator.AddService<MyService>(gameObject, replaceExisting: true);
void OnDestroy() => ServiceLocator.RemoveService<MyService>(this);
```
`AddService` throws `InvalidOperationException` if a live service of that type is already registered and `replaceExisting` is left `false` (the default) — pass `true` for the standard self-registering pattern above. Re-registering the **same** instance is a silent no-op: `GetService` may have cached it through its scene search before the service's own `Awake` ran (covered by `Tests/Editor/ServiceLocatorTests`).
Call `ServiceLocator.Clear()` on scene unload to prevent stale references — this is **not** done automatically.

### Logging
Always use `MUPLogger` instead of `Debug.Log`:
```csharp
MUPLogger.Info("message");
MUPLogger.Error("message", this);          // clickable in console
MUPLogger.Info("debug", editorOnly: true); // not printed in builds (the message string is still built)
```
`MinimumLevel` defaults to `Debug` in the Editor and `Warning` in builds: Info/Debug logs are not printed in a build unless the game lowers it at startup.

### Localization
`ToolkitLocalization` holds delegates set by the game (`Translator`, `LanguageGetter`, `LanguageSetter`); all toolkit code goes through it. Never call a localization plugin from the package: I2 is installed under `Assets` without an assembly definition, so no asmdef can reference it, and `versionDefines` only detects packages.

### Optional Input System
The asmdef references `Unity.InputSystem` by GUID and defines `MUP_INPUTSYSTEM` through `versionDefines` when `com.unity.inputsystem` is installed. Guard Input System code with `#if MUP_INPUTSYSTEM && ENABLE_INPUT_SYSTEM` and give an `#elif ENABLE_LEGACY_INPUT_MANAGER` fallback (see `TutorialManager.ReadPointer`).

## Audio system architecture

Full reference: `Docs/AudioSystem.md`.

- **Config**: one `AudioConfigSO` at `Resources/AudioConfig` (`AudioManager.ConfigResourcePath`) references the mixer, the default output groups (Music, Voice, SFX, UI, World), the default bus volumes and the mute sprites. No string lookup of mixer groups.
- **Volumes**: `AudioManager` (static) drives three `AudioBus` values — `Music = 0`, `SFX = 1`, `Voice = 2` (serialized, do not reorder) — each matching a mixer exposed parameter **named exactly** after it. It does not persist volumes: consumers save from `AudioManager.VolumeChanged` and restore with `SetVolume`.
- **Players** (ServiceLocator, one GameObject):

| Player | Rule | Key API |
|---|---|---|
| `MusicManager` | N simultaneous 2D loops (music and ambience), keyed by `AudioClip` | `Play(clip, volume, fade)`, `SetVolume`, `Stop`, `StopAll`, `IsPlaying` |
| `VoiceManager` | One voice at a time, a new one interrupts | `Play(VoiceLineSO)`, `Play(clip)`, `Stop`, `VoiceEnded` |
| `SFXManager` | Pooled one-shots: 2D, UI, 3D at a position | `Play(sound)`, `Play(sound, position)`, `PlayUI(sound)`, `Play(clip)` → `SoundHandle` |

- **Components**: `VoiceAgent` (voice on enable / hover / click), `RandomIntervalSound` (random variant at random intervals on its own `AudioSource`), `OneShotSound` (random variant once, on `Play()`), `AudioUpdater` (bus slider + mute), `AudioFocusHandler`.
- **World loops need no script**: a plain looping `AudioSource` routed to the World group.
- `SoundSO.CanPlay()` / `OnPlay()` / `OnStop()` are called by `SFXManager` only. Naming: "sound" = a `SoundSO` asset; "clip" = a raw `AudioClip` (music, voices).
- `SoundHandle` uses a per-source generation counter: a stale handle never stops a sound that reused its source. `VoiceAgent` stops only its own playback through `VoiceManager.PlayId`.
- "Is this source still playing" goes through `AudioManager.IsBusy` (also true while a non-preloaded clip loads after `Play()`).

## Object pool system

`MUP_ObjectPool<T>` is generic over any `Component` type — use a custom script (`Bullet`) or, for a prefab
with no distinguishing script, `Transform` (every GameObject has one).

```csharp
// Create
var pool = new MUP_ObjectPool<Bullet>();
pool.Initialize(baseSizeQueue: 10, maxSizeQueue: 20, maxSizeActive: 20, parent.transform, prefab.GetComponent<Bullet>());
MUP_ObjectPoolLocator.Add<Bullet>(pool);

// Use
Bullet bullet = MUP_ObjectPoolLocator.Get<Bullet>().Get(); // null if maxSizeActive is reached
MUP_ObjectPoolLocator.Get<Bullet>().Release(bullet); // never Destroy()
```

`baseSizeQueue` is only a capacity hint — instances are created lazily on first `Get()`, not pre-warmed by
`Initialize()`. `maxSizeActive` of 0 or less means no cap. `OnGetPoolAction`/`OnReturnPoolAction`/`OnDestroyPoolAction`
(`Action<T>`) receive the instance so pooled objects can reset their own state (position, rotation, particles)
when reused — do this on get, not in `Awake`/`OnEnable` (pooled instances only run those once).

The pool counts its active instances itself (`active`), not through Unity's pool: instances destroyed with their scene
must free their slot, and `Clear()` must not lose the active ones. The locator treats a pool whose parent was destroyed
as absent, so a scene can register its pool again when it is reloaded.

## UI system

- `UI_Base` — abstract base for all canvases; exposes `Show()` / `Hide()` / `IsVisible` via `CanvasHelper` (fetched in `Awake`, not `Start`).
- `CanvasHelper` — requires `Canvas` + `CanvasGroup` on the same GameObject; toggles both `enabled` and `interactable`/`blocksRaycasts` together, always explicitly on `Awake` (not just when `hideOnStart` is true) so the two never start out of sync. Raises `Shown` / `Hidden` on real transitions only. A `Show()` / `Hide()` received before `Awake` wins over `hideOnStart`; such a `Show()` starts from hidden, so the transition and `Shown` still play on a canvas authored enabled.
- `UINavigator` — optional stack of screens (ServiceLocator). The visible screens are always derived from the stack in `Refresh()`: the top one, and the ones below as long as only overlays cover them. `Entry.isShown` is the state asked by the navigator: a `Hidden` received while it is true means the screen closed itself and leaves the stack. A destroyed screen raises nothing: `Update` looks for it.
- `ICanvasTransition` — optional sibling component that animates the show/hide, implemented outside the Toolkit (`UIPanelTransition` of the VisualEffect package): the Toolkit must not reference that package. During an animated hide, `IsVisible` is already false while `Canvas.enabled` is still true: test `IsVisible`, never `Canvas.enabled`.

## Tutorial system

Full reference: `Docs/TutorialSystem.md`.

- Content lives on **scene components** on the screen root (`TutorialSequence` for the spotlight, `TutorialPanel` for the first-visit panel), not in ScriptableObjects: steps reference scene `RectTransform`s directly.
- `TutorialManager` (ServiceLocator, on the `TutorialCanvas` prefab) plays one tutorial at a time from a queue; the seen check runs when a request's turn comes. A tutorial whose owner is disabled/destroyed, or whose screen (`CanvasHelper` on the owner or a parent, via `TutorialScreen`) is hidden, is interrupted and not marked as seen. `playOnFirstShow` plays on that screen's `Shown`.
- Seen list = `HashSet<string>` of ids, in memory only: the game restores with `SetSeen` (no event) and saves on `SeenChanged` (same pattern as `AudioManager.VolumeChanged`). `waitForSeenRestore` holds the queue until the first `SetSeen`.
- `SpotlightMask` is a `Graphic` (with `[RequireComponent(typeof(CanvasRenderer))]`: uGUI 2.0's `Graphic` no longer adds it) drawing the dim as a mesh around a rounded hole, plus a frame (no stencil, no third-party Unmask), and an `ICanvasRaycastFilter`. The manager drives it with `Tick()` in its `LateUpdate`. A target off camera has no hole until `Tick()` sees it.
- The bubble is placed from `mask.TargetHole` (destination), never from the animated `mask.Hole`: otherwise it slides and its Auto side flips mid-move. It stays at alpha 0 while `mask.IsMoving`, then fades in (`TutorialPopup.SetAlpha`, CanvasGroup).
- Bubble placement is pure logic in `TutorialLayout` (static, tested): change it there and extend `Tests/Editor/TutorialLayoutTests`.
- The manager stops only voices it started (`VoiceManager.PlayId`).
- Gameplay steps: `TutorialStep.target` is a `Transform` — a RectTransform under a Canvas takes the UI path, anything else is a world target whose Renderer/Collider2D bounds `SpotlightMask` projects with `WorldCamera`. `SpotlightMask.Dim = false` draws nothing and lets every ray through, but keeps computing the hole (bubble and hand placement).
- `advanceOn` `TapTarget` (non-Button target) / `TapAnywhere` are polled in `LateUpdate` (after the EventSystem, so the target already got its click): judged at **press** (inside the hole / not `UIPointer.IsOverUI`), advanced on **release**. Press/release come from frame-to-frame state transitions plus the "this frame" flags — `wasPressedThisFrame` alone misses presses processed outside the frame loop (fixed update mode, the CLI's `simulate_pointer`).
- The tutorial never freezes gameplay itself: a dimmed step blocks taps only for world input that checks `UIPointer.IsOverUI` (the Controller's click-to-move does).

## Timer system

`TimerHandler` supports two modes set via `modeType`:
- `Countdown` — decreases from `duration` to 0.
- `Stopwatch` — increases from 0 to `duration`.

Bind a `TextMeshProUGUI` and/or a `Slider` in the Inspector; the component drives them automatically. Enable `useUnscaledTime` if the timer must keep running while `Time.timeScale` is 0 (e.g. pause menus).

Read `Duration` / `Mode` (public getters); use `SetDuration` / `SetMode` to change them. Both support `restart: false` to keep the timer running — elapsed time is preserved and correctly re-expressed across the mode switch (`ClampAtEnd` bounds `currentTime` to `[0, duration]` in both modes).

## Code conventions

- `PascalCase` for classes and methods; `camelCase` for locals; `_camelCase` for private fields.
- Expose Unity fields with `[SerializeField] private` — not `public`.
- `Awake` for self-initialisation; `Start` for cross-component references.
- New MonoBehaviour methods that touch the network or filesystem must be `async`/`await` with `try/catch`.
- Surround editor-only code with `#if UNITY_EDITOR`.
- Always log entry points of new public methods so behaviour can be verified at runtime.
