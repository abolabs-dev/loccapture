# Contributing to LocCapture

Thank you for helping. LocCapture is maintained by a very small team, so please read this page first. It helps us review your work faster.

## What we maintain

- **uGUI** text: `UnityEngine.UI.Text` and TextMeshPro (`TextMeshProUGUI`). This is the only UI system we support ourselves.
- **Keys** from Unity's Localization package and from the config file (`loccapture.config.json`).
- The **capture format** in `spec/`, and the **viewer** in `viewer/`.

Other UI systems (UI Toolkit, FairyGUI, NGUI, …) and other localization systems are welcome as contributions. LocCapture has no public extension API yet, so support for them must be added to the package itself through a pull request. Please open an issue first and tell us what you plan, so we can agree on the approach before you write a lot of code.

## Reporting a problem

Please include:

- your Unity version and render pipeline (URP, HDRP or Built-in)
- the platform and scripting backend (Mono or IL2CPP)
- what you did, what you expected, and what happened
- the Console messages that start with `LocCapture`

If you can, attach a `capture.json` that shows the problem. **Do not post screenshots or text from an unreleased game** unless you are allowed to. A small test scene that shows the problem is the most helpful.

We answer issues when we can. We cannot promise how fast.

## Pull requests

1. Keep each pull request about one thing.
2. Add a test, or a demo scene change, that shows your change works.
3. Run all tests (see below). They must pass.
4. If your change affects the capture format, update `spec/` in the same pull request. Before 1.0 the format may change, but every change must be written down there.
5. Write code, comments and docs in English.

## Repository layout

```
unity/          the Unity package (com.abolabs.loccapture)
  Runtime/      capture code (Editor and Development Builds only)
  Editor/       build step that leaves the runtime code out of release builds
  Tests/        Edit Mode and Play Mode tests
  Samples~/     the Demo sample
spec/           capture format specification, JSON Schema, example
viewer/         offline viewer (one HTML file) and its tests
dev-project/    test project: URP, TextMeshPro, Localization, Input System
min-project/    test project: Built-in pipeline, legacy Text, old Input Manager
```

## Running the tests

Both test projects load the package from `../../unity`.

**In the Editor:** open `dev-project` or `min-project` with Unity 6000.3, open **Window > General > Test Runner**, and run all **EditMode** and **PlayMode** tests. Three `GameView` tests only run in the Editor window; in batch mode they are ignored.

**From the command line** (replace `<Unity>` with the path to your Unity editor):

```
"<Unity>" -batchmode -nographics -projectPath dev-project -runTests -testPlatform EditMode -testResults editmode.xml
"<Unity>" -batchmode -projectPath dev-project -runTests -testPlatform PlayMode -testResults playmode.xml
```

Do the same for `min-project`.

**Viewer:** needs Node.js 18 or later, no other packages.

```
node --test viewer/tests/viewer-core.test.mjs
```

## License

By contributing, you agree that your contribution is released under the [MIT License](LICENSE).
