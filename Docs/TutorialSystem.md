# Tutorial System

Tutorials in two forms, played one at a time by a single manager:

- **Spotlight** ([`TutorialSequence`](../Runtime/Scripts/Tutorial/TutorialSequence.cs)): the screen is dimmed, a hole highlights one element at a time and a bubble explains it. Elements are UI or **world objects** (gameplay tutorials: "tap the map to move", "tap the chest"), and a step can wait for the player's real tap.
- **Panel** ([`TutorialPanel`](../Runtime/Scripts/Tutorial/TutorialPanel.cs)): a large panel with a title, a text, an image or a video, shown the first time a screen opens.

---

## 🚀 Setup (3 steps)

1. Drag `Runtime/Prefabs/TutorialCanvas.prefab` into the scene (one per scene, it registers [`TutorialManager`](../Runtime/Scripts/Tutorial/TutorialManager.cs) in the `ServiceLocator`).
2. On the screen to explain (its root GameObject), add:
   - `TutorialSequence`: one step per element, drag the element's `RectTransform` into **Target** and type the text;
   - or `TutorialPanel`: title, text, image or video.
3. Keep **Play On First Enable** ticked (the tutorial plays when the screen opens, once), or call `Play()` / `Replay()` from a button (e.g. an info button that replays the tour).

No offsets to tune: the hole follows its target every frame (moving, animated, resized, on any Overlay or Camera canvas) and the bubble goes on the side with the most free space, inside the screen.

---

## 🔦 TutorialSequence (spotlight)

| Field | Role |
|---|---|
| `id` | Stable id stored in the seen list. Never change it once shipped. Empty = GameObject name. |
| `playOnFirstEnable` | Plays when the screen is enabled, unless already seen. |
| `playOnFirstShow` | Plays when the screen holding it is shown (`CanvasHelper` of a `UI_Base`, on itself or a parent), unless already seen. Use it for `UI_Base` screens: they are shown through their canvas, so their GameObject is never re-enabled and `playOnFirstEnable` does not fire. |
| `steps` | List of [`TutorialStep`](../Runtime/Scripts/Tutorial/TutorialStep.cs). |

| Step field | Role |
|---|---|
| `target` | Element to highlight: a UI `RectTransform`, or a world `Transform` (see *Gameplay tutorials*). Empty = centered bubble without a hole (intro, conclusion). An **inactive** target skips the step (feature not unlocked yet...). |
| `text` / `localizationTerm` | Bubble text. The term wins when the game translates it (see [Localization](Localization.md)). |
| `voice` | Optional `VoiceLineSO`, read by the speaker button (or automatically, see `autoPlayVoice`). |
| `bubbleSide` | `Auto` (most free space; ties: Bottom, Top, Right, Left) or a forced side, still clamped inside the screen. |
| `padding` | Space around the target inside the hole. |
| `advanceOn` | `NextButton`: the bubble's Next. `TapTarget`: Next is hidden, the tap goes through the hole to the target and advances the step (a target `Button` advances on its own `onClick`; any other target on a tap that starts inside the hole). `TapAnywhere`: Next is hidden, any tap that reaches the game (not caught by UI, the bubble included) advances the step; it needs `dimScreen` off, since the dim layer catches every tap (otherwise Next is shown and a warning logged). A `TapTarget` step also advances when its target is hidden or destroyed, or when the popup holding it closes. |
| `dimScreen` | On (default): the screen is dimmed and taps outside the hole are blocked. Off: nothing is dimmed or blocked; the target still places the bubble and the hand. |
| `showHand` / `handOffset` | Shows the animated tapping hand, fingertip on the target's center plus `handOffset` (canvas units). |

With `NextButton`, a click inside the hole acts as Next and never reaches the element. With `dimScreen` on, clicks outside the hole are always blocked.

A tap is judged where it **starts** (inside the hole, or outside the UI) and advances the step on **release**, so the target still receives its click and a camera that follows the player cannot move the hole away from the finger.

---

## 🎮 Gameplay tutorials (world targets)

Steps chain **action after action**: a step advances on the player's tap itself, never at the end of the action it starts (the player walks while the next step shows). No gameplay code talks to the tutorial.

- **World target**: any `Transform` outside a Canvas. The hole surrounds the bounds of its first `Renderer` (searched in children), else its first `Collider2D`, else its position, projected by `TutorialManager.worldCamera` (empty = `Camera.main`). It follows the object and the camera every frame; a target behind the camera gets its hole once it is visible. Point the target at the visual (e.g. the character's `Visual` child) rather than a root holding unrelated renderers.
- **Freezing the player**: a dimmed step blocks every tap outside the hole, as long as the game's world input ignores taps caught by UI. The Controller's `ClickToMoveController2D` does it (`ignoreClicksOverUI`); a custom input checks [`UIPointer.IsOverUI`](../Runtime/Scripts/UI/UIPointer.cs) before acting. Without that check the dim layer is only visual: a click read straight from the Input System goes through every UI.
- **Taps** are read from the Input System when the package is present (`MUP_INPUTSYSTEM`), otherwise from the legacy Input (touches simulate the mouse). The scene needs an `EventSystem`.

Recipe — move, then harvest (click-to-move game):

| Step | `target` | `dimScreen` | `showHand` | `advanceOn` | Text |
|---|---|---|---|---|---|
| 1 | Player's `Visual` | off | on, `handOffset` in front of the player | `TapAnywhere` | "Tap the map to move" |
| 2 | The object to harvest | on | on | `TapTarget` | "Tap the chest to harvest it" |

Step 1 does not freeze the player on purpose: the expected tap is the move itself (and nothing moves before it). Step 2 freezes everything but the object: the tap through the hole reaches it (`IPointerClickHandler` through a `Physics2DRaycaster` on the camera, e.g. an Interactions `InteractionTriggerPointer`) and the click-to-move, so the player also walks to it. If the interaction needs the player in range, place the object in range at that moment.

---

## 🪧 TutorialPanel (first-visit panel)

| Field | Role |
|---|---|
| `id`, `playOnFirstEnable`, `playOnFirstShow` | Same as `TutorialSequence`. |
| `title` / `titleTerm`, `text` / `textTerm` | Texts, with optional [localization](Localization.md) terms. |
| `image` | Illustration, shown when there is no video. |
| `video` | `VideoClip`, played muted in a loop. |
| `videoUrl` | Path relative to `StreamingAssets` (or a full `http(s)://` URL). Wins over `video`. **Required on WebGL**, where `VideoClip` assets are not supported. |
| `voice` | Optional `VoiceLineSO`. |

The video is muted on purpose: the voice line carries the audio. A video that fails to load is hidden and logs a warning.

---

## 🎛️ TutorialManager

Settings on the prefab root:

| Field | Role |
|---|---|
| `bubbleSpacing` | Distance between the hole and the bubble. |
| `bubbleFadeDuration` | Fade-in of the bubble. Between two steps the hole glides to the next target while the bubble stays hidden, then the bubble fades in at its final place (it never slides). |
| `screenMargin` | Minimum distance between the bubble and the screen edges. |
| `allowSkip` | Shows Skip on the bubble. Skipping marks the tutorial as seen. |
| `autoPlayVoice` | Plays each voice line automatically. |
| `waitForSeenRestore` | Holds every tutorial until `SetSeen` is called (see *Saving*). |
| `worldCamera` | Camera projecting world targets. Empty = `Camera.main`, resolved when needed. |
| `hand` | The animated tapping hand (`Hand` node of the prefab), sibling of the mask. Empty = no hand. |

API:

```csharp
var tutorials = ServiceLocator.GetService<TutorialManager>();
tutorials.Play(sequence, force: false); // same as sequence.Play() / sequence.Replay()
tutorials.Next(); tutorials.Skip(); tutorials.Close();
bool seen = tutorials.HasSeen("menu_tour");
tutorials.ResetSeen();

tutorials.TutorialStarted   += id => ...;
tutorials.StepChanged       += (id, stepIndex) => ...;
tutorials.TutorialCompleted += (id, skipped) => ...; // analytics
tutorials.SeenChanged       += () => ...;            // save
```

Rules:
- **One tutorial at a time.** Requests wait in a queue (a panel requested during a spotlight shows after it). The seen check happens when its turn comes.
- **Seen** = completed, skipped or closed. Never replayed by `Play()`, always by `Replay()`.
- **Screen closed mid-tutorial** (owner disabled or destroyed, or its `UI_Base` screen hidden through its `CanvasHelper`): the tutorial stops and is **not** marked as seen. A queued tutorial whose screen is closed when its turn comes is dropped.
- Voices: the manager only stops a voice it started itself, never one the game played since.

---

## 💾 Saving the seen tutorials

The toolkit saves nothing (same pattern as `AudioManager` volumes). The game restores the list with `SetSeen` and saves it on `SeenChanged`, wherever it keeps its progress:

```csharp
void Start()
{
    var tutorials = ServiceLocator.GetService<TutorialManager>();
    tutorials.SetSeen(savedIds);                                  // does not raise SeenChanged
    tutorials.SeenChanged += () => Save(tutorials.Seen);          // PlayerPrefs, Firestore, server...
}
```

Without `SetSeen`, the tutorials play again on every launch. When the save loads asynchronously (Firebase...), tick `waitForSeenRestore`: nothing plays before the first `SetSeen`, so a "first time" tutorial never shows to a player who already saw it.

Ids are strings: adding a tutorial in an update shows it to existing players, and removing one leaves a harmless id in their save.

---

## 🎨 Customizing the look

The prefab is a neutral starting point: make a **prefab variant** of `TutorialCanvas` and restyle the bubble, the panel, the mask color and the button labels. [`TutorialPopup`](../Runtime/Scripts/Tutorial/TutorialPopup.cs) only needs its body text; every other reference (title, step counter, image, video, Next, Skip, Close, speaker) is optional and hidden when unused.

The bubble's **step counter** ("2/5") counts only the steps that actually play: a step skipped because its target is inactive leaves no gap. It is hidden for single-step tutorials and on the panel. To replace the text with **page dots**, set the popup's *Step Dots Container* (with a horizontal layout group), *Step Dot Template* (an inactive `Image` child of it, cloned once per step) and the two dot sprites: the current step gets *Step Dot Current*, the others *Step Dot Other*, and the text is hidden. To remove the counter, clear *Step Counter Text* (and the dots) in your variant. Keep the `Bubble` a direct sibling of the `SpotlightMask`.

[`SpotlightMask`](../Runtime/Scripts/Tutorial/SpotlightMask.cs) is a `Graphic`:
- its color is the dim color. The prefab uses 95% alpha on purpose: in a **Linear color space** project, UI blending makes 80% black read as mid grey. Lower it for a Gamma project;
- `moveDuration`: the hole's travel time between targets (unscaled time, works while paused). 0 = instant;
- `cornerRadius`: rounded corners of the hole (capped at half its smaller side);
- `outlineColor` / `outlineWidth`: frame drawn around the hole to draw the eye. Width 0 = no frame.

The **hand** (`Hand` > `Ripple` + `Finger`) is a placeholder: swap `Finger`'s sprite in your variant, keeping its pivot on the fingertip (the `Hand` position is the tap point). Its loop is `Runtime/Animations/TutorialHandTap.anim` (finger press, then a ripple), on an Animator in **Unscaled Time**, so it keeps tapping while the game is paused.

The prefab's cards and buttons use `Runtime/Sprites/TutorialRoundedRect.png` (9-sliced, 32 px corners at a pixels-per-unit multiplier of 1): change an `Image`'s *Pixels Per Unit Multiplier* to change its corner radius (radius = 32 / multiplier).

---

## ⚠️ Limits

- Rounded-rectangle hole only (no circle or custom shape); clicks are tested against the full rectangle.
- A target outside the screen (e.g. inside a scrolled `ScrollRect`) is not scrolled into view: bring it on screen before its step.
- Button labels of the prefab are in English: localize them in your variant.
- A gameplay step advances on the tap, not on its outcome: a `TapAnywhere` tap off the NavMesh still advances. Steps that must wait for a long action to finish are not supported.
---

## 🧪 Sample

`Samples~/_Scenes/TutorialScene`: a menu with a 5-step spotlight (intro, three buttons, then a real click on Shop with `TapTarget`), a shop screen with a first-visit panel and its illustration, an info button that replays the tour, and [`TutorialSaveExample`](../Samples~/Scripts/TutorialSaveExample.cs) saving the seen list in PlayerPrefs (with `waitForSeenRestore`).

Gameplay tutorial: the Controller package's `Controller2DTutorialScene` sample (isometric map, click-to-move) plays step 1 of the recipe above, "tap the map to move".
