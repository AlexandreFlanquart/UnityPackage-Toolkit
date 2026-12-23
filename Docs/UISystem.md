# UI Management System

Small set of helpers to make UI show/hide and canvas interaction consistent across a project.

## 📋 Overview

UI system:
- **Canvas management**: [`UI_Base.cs`](../Runtime/Scripts/UI/UI_Base.cs) and [`CanvasHelper.cs`](../Runtime/Scripts/UI/CanvasHelper.cs)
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
- `hideOnStart` option to automatically hide at startup — applied explicitly on `Awake()` either way, so `Canvas`/`CanvasGroup` never start out of sync even if authored inconsistently in the Inspector
- `IsVisible` read-only property to query the current state

**Animated show/hide:** put a component implementing [`ICanvasTransition`](../Runtime/Scripts/UI/ICanvasTransition.cs) on the same GameObject, e.g. `UIPanelTransition` of the VisualEffect package. `Show()` / `Hide()` are called as usual. On hide, `IsVisible`, `Hidden` and the raycast blocking change at once; `Canvas.enabled` goes off when the animation ends. The state applied on `Awake` is never animated.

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


