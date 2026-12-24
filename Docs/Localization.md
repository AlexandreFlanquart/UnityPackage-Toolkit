# Localization

[`ToolkitLocalization`](../Runtime/Scripts/Localization/ToolkitLocalization.cs) links the toolkit to your game's localization. The game sets it once at startup; without it, the tutorials show their raw texts and a `VoiceLineSO` plays its first clip.

The toolkit cannot call I2 Localization by itself: I2 is installed under `Assets` without an assembly definition, and a package cannot reference such code.

## Setup with I2 Localization

Add this script to the game (outside any assembly definition, like I2):

```csharp
using I2.Loc;
using MyUnityPackage.Toolkit;
using UnityEngine;

public static class LocalizationSetup
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Init()
    {
        ToolkitLocalization.Translator = term => LocalizationManager.GetTranslation(term);
        ToolkitLocalization.LanguageGetter = () => LocalizationManager.CurrentLanguageCode;
        ToolkitLocalization.LanguageSetter = code => LocalizationManager.CurrentLanguageCode = code;
    }
}
```

## API

| Member | Role |
|---|---|
| `Translator` | Term → translation, or null / empty when unknown (the raw text is then used). |
| `LanguageGetter` / `CurrentLanguage` | Current language code (`fr`, `fr-FR`...). |
| `LanguageSetter` / `SetLanguage(code)` | Changes the language, then raises `LanguageChanged`. |
| `NotifyLanguageChanged()` | Call it when the game changes the language without `SetLanguage`, so `LanguageSwitcher` follows. |

## Used by

- `TutorialSequence` / `TutorialPanel`: the `...Term` fields ([TutorialSystem](TutorialSystem.md)). A tutorial already on screen keeps its language.
- `VoiceLineSO`: the clip of the current language; `fr` also matches `fr-FR` ([AudioSystem](AudioSystem.md)).
- `LanguageSwitcher`: the language toggles of a settings screen ([UISystem](UISystem.md)). Its codes must be the ones `LanguageGetter` returns, with or without the region.
