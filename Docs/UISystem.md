# UI Management System

Small set of helpers to make UI show/hide and canvas interaction consistent across a project.

## 📋 Overview

UI system:
- **Canvas management**: [`UI_Base.cs`](../Runtime/Scripts/UI/UI_Base.cs) and [`CanvasHelper.cs`](../Runtime/Scripts/UI/CanvasHelper.cs)
- **Navigation** (optional): [`UINavigator.cs`](../Runtime/Scripts/UI/UINavigator.cs)
- **Safe area handling**: [`SafeAreaFitter.cs`](../Runtime/Scripts/UI/SafeAreaFitter.cs)

---

## 🎨 Canvas Management

### [`UI_Base.cs`](../Runtime/Scripts/UI/UI_Base.cs)
Abstract base class for all UI components.

```csharp
public abstract class UI_Base : MonoBehaviour
{
    private CanvasHelper canvasHelper = default; // fetched in Awake()

    public bool IsVisible { get; }        // Current shown/hidden state
    public virtual bool CanGoBack => true // false = UINavigator.Back() is refused
    public virtual void Show()            // Shows the canvas
    public virtual void Hide()            // Hides the canvas
}
```

**Usage:**
```csharp
public class MainMenuUI : UI_Base
{
    public void OnPlayButtonClicked()
    {
        Hide(); // Hide the main menu
    }
}
```

### [`CanvasHelper.cs`](../Runtime/Scripts/UI/CanvasHelper.cs)
Handles showing/hiding canvases with interaction support.

**Features:**
- Enables/disables the `Canvas`
- Controls `CanvasGroup.interactable` and `CanvasGroup.blocksRaycasts`
- `hideOnStart` option to automatically hide at startup — applied explicitly on `Awake()` either way, so `Canvas`/`CanvasGroup` never start out of sync even if authored inconsistently in the Inspector. A `Show()` or `Hide()` called before this `Awake` (from another script's `Awake`) wins over it
- `IsVisible` read-only property to query the current state

**Animated show/hide:** put a component implementing [`ICanvasTransition`](../Runtime/Scripts/UI/ICanvasTransition.cs) on the same GameObject, e.g. `UIPanelTransition` of the VisualEffect package. `Show()` / `Hide()` are called as usual. On hide, `IsVisible`, `Hidden` and the raycast blocking change at once; `Canvas.enabled` goes off when the animation ends. The state applied on `Awake` is never animated.

---

## 🧭 Navigation

### [`UINavigator.cs`](../Runtime/Scripts/UI/UINavigator.cs)
Optional stack of `UI_Base` screens: open a screen, come back to the previous one, with the Android back button and Escape handled. A screen shown with `Show()` alone is never touched.

**Setup:** put one `UINavigator` in the scene (it registers itself in the `ServiceLocator`), then open the first screen from code:

```csharp
void Start()
{
    var navigator = ServiceLocator.GetService<UINavigator>();
    navigator.Open(menu);                 // root of the stack
    navigator.BackAtRoot += AskToQuit;    // back pressed on the root
}
```

`Open`, `OpenOverlay` and `Back` can be wired directly to a button's `On Click`.

| Call | Effect |
|---|---|
| `Open(screen)` | Shows it and hides the current ones. A screen already in the stack is returned to: the ones above it are closed. |
| `OpenOverlay(screen)` | Shows it over the current ones, which stay shown (popup). |
| `Back()` | Closes the top screen and shows what it covered. The root never closes: `BackAtRoot` is raised instead. |
| `Current` | Screen on top, or null. |

- A screen that closes itself with `Hide()` (its own close button), or that is unloaded with its scene, leaves the stack, and the screen below comes back. So do not call `Hide()` before `Open(other)`: the navigator hides the current screen itself, and `Back` could not return to it.
- Override `CanGoBack` to refuse the back button on a screen (mandatory update, loading).
- Untick `Handle Back Button` to call `Back()` yourself.

---

## 🌍 Language choice

[`LanguageSwitcher.cs`](../Runtime/Scripts/Localization/LanguageSwitcher.cs) drives the language toggles of a settings screen. Fill **Toggles** and, in the same order, **Languages** with their codes (`fr`, `en`...; empty = the toggle's GameObject name). `fr` also covers `fr-FR`; a language without a toggle leaves them as they are. Leave one toggle ticked in the prefab: a `ToggleGroup` with none ticked ticks its first one, which changes the language. It works through [`ToolkitLocalization`](Localization.md).

---

## 📱 Safe Area

### [`SafeAreaFitter.cs`](../Runtime/Scripts/UI/SafeAreaFitter.cs)
Fits a `RectTransform` to `Screen.safeArea` — keeps content clear of camera notches/punch-holes, rounded corners, and the status/gesture bars.

```csharp
[RequireComponent(typeof(RectTransform))]
public class SafeAreaFitter : MonoBehaviour
{
    public float MinimumMargin { get; set; }  // canvas units, per edge: max(system inset, value)
    public bool SymmetricSides { get; set; }  // larger of left/right applied to both sides
    // Re-applied only when Screen.safeArea, the resolution or the canvas scale actually change
}
```

**Usage:** attach to a full-stretch panel whose parent covers the whole screen (the Canvas, or a full-screen layer under it), and parent all interactive UI content under it so it inherits the safe area automatically. Full-screen backgrounds stay outside it, so they still reach the screen edges. The notch side is read from `Screen.safeArea`, never assumed.

| Field | Default | Effect |
|---|---|---|
| `Minimum Margin` | 0 | Comfort margin from every edge, in canvas units. Each edge uses **max(system inset, value)**: it does not stack on a small inset (iPad Home indicator), and the notch still wins where it is larger. |
| `Symmetric Sides` | off | Applies the larger side margin to both sides, so a one-sided notch does not shift centered content. |

With both at their default, the fitted area is exactly `Screen.safeArea`.


