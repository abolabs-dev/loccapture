# Changelog

All notable changes to this package are listed here. Versions follow [Semantic Versioning](https://semver.org/). Before 1.0, any release may include breaking changes.

## [0.1.2] - 2026-12-04

### Fixed

- IL2CPP: LocCapture did not start in Development Builds made with the IL2CPP scripting backend (no button, F12 did nothing). No game code references the LocCapture runtime assemblies, so Unity's code stripping left them out of the build. Each runtime assembly is now marked with `[assembly: AlwaysLinkAssembly]`, so it is kept in Development Builds. Release builds are not changed: they still contain no LocCapture code or assemblies.

## [0.1.1] - 2026-12-03

### Fixed

- Unity 2023.2: LocCapture did not start in Development Builds (no button, F12 did nothing). Unity 2023.2 left assemblies limited to the Editor and Development Builds out of its list of start-up methods.

### Changed

- The runtime code is now wrapped in `#if UNITY_EDITOR || DEVELOPMENT_BUILD` instead of an assembly define constraint. A new Editor build step (`LocCapture.Editor`) removes the LocCapture runtime assemblies from builds that are not Development Builds. Release builds still contain no LocCapture code or assemblies.

## [0.1.0] - 2026-12-03

First public preview.

### Added

- Runtime capture of active uGUI text components (`UnityEngine.UI.Text` and TextMeshPro) with F12 or an on-screen button, including text that is off screen or hidden behind other UI.
- A screenshot with text, and a screenshot without text when all text can be hidden. If some text cannot be hidden, only the screenshot with text is saved and the capture still succeeds.
- Text box position in screenshot pixels for Screen Space Overlay, Screen Space Camera and World Space canvases (with the four corners for rotated or tilted boxes).
- Font, font size, auto size, alignment, wrapping, spacing, color and overflow behavior of each text.
- Localization keys from Unity's Localization package (`LocalizeStringEvent`), when present.
- Localization keys from your own components, set up with `loccapture.config.json`, when present. Texts without a key found get `"key": null`; the displayed text is never used as a key.
- Works with the old Input Manager and with the Input System package.
- Compiled only in the Editor and in Development Builds.
- Demo sample with a Full scene (TextMeshPro and Unity Localization) and a Legacy scene (`UnityEngine.UI.Text` only).
- Capture format specification 0.1, with a JSON Schema and an example.
- Offline viewer (`viewer/loccapture-viewer.html` in the GitHub repository; it is not part of the Unity package).
