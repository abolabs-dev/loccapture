# LocCapture — Guide for AI assistants

This file is written to be given, as a whole, to an AI assistant that helps a developer set up or troubleshoot LocCapture. It repeats the README and adds the details an assistant needs. It describes **LocCapture 0.1.2** and **capture format 0.1**. If the developer uses another version, check the repository for a newer copy of this file.

Facts in this file are exact. If something is not written here, do not assume it exists. In particular: LocCapture has **no public C# API** for extensions, no network features, and no integration with any localization platform.

---

## 1. What LocCapture is

A Unity package that, at runtime, saves:

- every active **uGUI** text component in the loaded scenes (the exact rule is in section 5), whether it is visible or not: its text, its localization key when one can be found, box position in screenshot pixels, style and overflow behavior
- a screenshot with the text (`screen_full.png`)
- a screenshot of the same frame with the text hidden (`screen_notext.png`), **only when every captured text could be hidden**. Otherwise this file is not written, `images.noText` is `null`, and the capture still succeeds.

Not every text gets a key. Keys come only from the sources in section 7. When none is found, `key` is `null`.

Purpose: give translators and reviewers visual context for each string, so they can check fit and find keys.

- Package name: `com.abolabs.loccapture`
- Repository: `https://github.com/abolabs-dev/loccapture`
- License: MIT
- Maintained by Abo Labs

## 2. Support and test status (0.1.2)

| Item | Status |
|---|---|
| Supported text components | `UnityEngine.UI.Text`; `TMPro.TMP_Text` subclasses that render through a uGUI Canvas (for example `TextMeshProUGUI`); subclasses of both |
| Not supported | UI Toolkit, FairyGUI, NGUI, `TextMeshPro` (3D, non-Canvas), `TextMesh`, IMGUI |
| Canvas modes | Screen Space Overlay, Screen Space Camera, World Space |
| Tested Unity version | 6000.3.29f1 and 2023.2.20f1. No minimum version is declared. |
| Tested platforms | Windows; Editor Play Mode and Windows Development Build. Mono backend: Unity 6000.3.29f1 and 2023.2.20f1. IL2CPP backend: Unity 2023.2.20f1 with legacy `Text` only (Development Build and release build) |
| Not tested yet | IL2CPP with Unity 6000.3.29f1; IL2CPP with TextMeshPro, Unity Localization or the Input System package; macOS, Linux, Android, iOS, consoles, WebGL |
| Tested render pipelines | URP, Built-in |
| Input | F12 works with the old Input Manager and with the Input System package (tested 1.20.1 and 1.7.0). The on-screen button always works. |
| TextMeshPro | Optional. Supported when uGUI 2.0+ is present (Unity 2023.2 and later) or the `com.unity.textmeshpro` package is installed. |
| Unity Localization | Optional. Keys are read automatically when `com.unity.localization` is installed (tested 1.5.14 and 1.4.5). |

## 3. Install

Requires Git on the machine.

Unity: **Window > Package Manager > + > Add package from git URL...**

```
https://github.com/abolabs-dev/loccapture.git?path=/unity#v0.1.2
```

Or add this line to `Packages/manifest.json` under `"dependencies"`:

```json
"com.abolabs.loccapture": "https://github.com/abolabs-dev/loccapture.git?path=/unity#v0.1.2"
```

The package depends only on `com.unity.ugui`.

## 4. When the code exists

All LocCapture runtime code is inside `#if UNITY_EDITOR || DEVELOPMENT_BUILD`. When you build without Development Build, an Editor build step (`LocCapture.Editor`) also removes the LocCapture runtime assemblies from the build.

- Editor Play Mode: active.
- Development Build: active.
- Release build (Development Build unchecked): **no LocCapture code is included**. F12 and the button do nothing because they do not exist.

LocCapture starts by itself after the first scene loads (`RuntimeInitializeOnLoadMethod`). It creates one hidden GameObject named `LocCapture` in `DontDestroyOnLoad`. No setup in scenes is needed.

## 5. Taking a capture

Trigger: press **F12**, or click the **LocCapture** button (IMGUI, top-right of the screen).

What happens:

1. `Time.timeScale` is set to 0.
2. All supported text components are collected, and keys are read.
3. Screenshot with text is taken.
4. Text is hidden by setting the alpha of their `CanvasRenderer`s to 0 (this also hides TMP sub-meshes, outlines and shadows). LocCapture checks that every one is hidden.
5. Screenshot without text is taken.
6. Everything is restored: time scale, alphas, the button.
7. Files are written to a temporary folder, then renamed to the final folder.

If hiding the text fails for any node, `screen_notext.png` is not written and `images.noText` is `null`. The capture itself still succeeds.

If anything else fails, everything is restored, the temporary folder is deleted, and the Console shows `LocCapture: capture failed: <reason>`. (If even the temporary folder cannot be deleted, it stays as a folder whose name starts with `.tmp-`; you can delete it.)

On success, the Console shows `LocCapture: capture written to <folder>`.

### Which text components are captured

A component is captured only if all of these are true:

- it is a supported type (section 2)
- its GameObject is active in the hierarchy and the component is enabled
- it belongs to an enabled Canvas
- it is not part of LocCapture itself

Text that is off screen, covered, masked or transparent is still captured. LocCapture does not judge visibility.

## 6. Output

Folder: `Application.persistentDataPath/LocCapture/<UTC time>_<active scene name>/`

- Example name: `20261202T160702Z_Shop`
- If the name already exists, `_2`, `_3`, … is added.
- Windows default: `C:\Users\<user>\AppData\LocalLow\<Company Name>\<Product Name>\LocCapture\`

Files:

| File | Content |
|---|---|
| `capture.json` | All data (UTF-8, no BOM) |
| `screen_full.png` | Screenshot with text |
| `screen_notext.png` | Screenshot without text (may be missing, see section 5) |

### capture.json — main fields

Full specification: `spec/capture-format-v0.1.md`. JSON Schema: `spec/capture-v0.1.schema.json`.

Top level: `specVersion` (`"0.1"`), `tool`, `engine`, `app`, `capturedAt`, `session`, `scenes`, `locale`, `screen`, `images`, `nodes`.

- `locale` is always `null` in 0.1.2. LocCapture does not read the current language.
- `images.full` / `images.noText`: `{ file, width, height }`. Read file names from here; do not assume them.

Each item in `nodes`:

| Field | Meaning |
|---|---|
| `id` | First 16 hex chars of SHA-256 of `path`. Identifies a position in the hierarchy, not a string. A reused UI object (list item) keeps its `id` while its text changes. |
| `path` | Hierarchy path with indices, for example `Shop[0]/Canvas[0]/Title[0]` |
| `component` | Full type name, for example `UnityEngine.UI.Text` |
| `text` | Text as stored in the component, rich text tags included. It may be a translation, not the source text. |
| `key` | Object or `null`. See section 7. |
| `rect` | `{ x, y, w, h }` in pixels of `screen_full.png`, origin top-left. May be negative or larger than the image when the text is off screen. |
| `corners` | Present for rotated or tilted boxes: 4 points, top-left, top-right, bottom-right, bottom-left |
| `pxPerUnit` | Multiply `style.fontSize` by this to get the font size in pixels |
| `overflow` | `visible`, `clip`, `ellipsis` or `shrink` |
| `style` | font, fontSize, autoSize, fontStyle, align, wrap, lineSpacing, characterSpacing, color, richText |
| `canvas` | root canvas path, renderMode, sorting layer and order |
| `native` | engine-specific settings, for information only |

## 7. Localization keys

LocCapture **never uses the displayed text as a key**. When no key is found, `key` is `null`. `null` does not mean the text is hard-coded; it only means no adapter found a key.

Order of checks for each text component (first key found wins):

1. **Unity Localization**: a `LocalizeStringEvent` on the same GameObject. `key.source` is `"unity-localization"`.
2. **Config file entries**, in the order they appear in the file. `key.source` is `"config"`.

### The config file

File name: `loccapture.config.json`. Search order (the first file that exists is used; the other is ignored):

1. `Application.persistentDataPath/LocCapture/loccapture.config.json`
2. `Application.streamingAssetsPath/LocCapture/loccapture.config.json` (in a project: `Assets/StreamingAssets/LocCapture/loccapture.config.json`; this one is included in builds)

If no file exists, only Unity Localization keys are read.

Format:

```json
{
  "configVersion": 1,
  "keyAdapters": [
    { "component": "MyGame.UI.LocalizedText", "keyField": "key", "tableField": "table", "fallbackKeyField": "sourceKey" },
    { "component": "TextKey", "keyField": "id", "table": "Common" }
  ]
}
```

| Field | Required | Type | Meaning |
|---|---|---|---|
| `configVersion` | yes | integer `1` | |
| `keyAdapters` | yes | array | One entry per key component type |
| `component` | yes | non-empty string | Class name. A name with `.` or `+` must equal the full type name exactly. A name without them is compared with the short class name. |
| `keyField` | yes | non-empty string | Field holding the key |
| `tableField` | no | non-empty string or `null` | Field holding the table name |
| `table` | no | non-empty string or `null` | Fixed table name for this component |
| `fallbackKeyField` | no | non-empty string or `null` | Field read when `keyField` is empty |

How an entry is applied:

- The key component must be on the **same GameObject** as the text component (`GetComponent`).
- Fields are read by reflection: **instance fields** only (public, private or protected, including fields declared in base classes). **Properties are not supported.**
- Field types allowed: `string`, `sbyte`, `byte`, `short`, `ushort`, `int`, `uint`, `long`, `ulong`. Integers are written as decimal strings.
- "Empty" means `null` or `""`. Spaces are kept as they are; values are not trimmed.
- Key: if `keyField` is not empty, its value is the key. Otherwise, if `fallbackKeyField` is set and not empty, that value is the key. Otherwise this entry gives no key.
- Table: from `tableField` (empty → `null`), else `table`, else `null`.
- `table` and `entry` are written as separate fields. They are never joined.

### Config errors

The config file is read again at the start of every capture. A config file with any error makes **every capture fail** until it is fixed; after fixing it, just capture again (no restart needed). The Console message starts with `LocCapture: capture failed:` and includes `Configuration file '<path>':` and the reason. Reasons:

| Message contains | Meaning / fix |
|---|---|
| `not valid JSON` (with an offset) | Fix the JSON syntax at that character position. |
| `duplicate key` | The same key appears twice in one object. Remove one. |
| `Cannot read the configuration file` | The file cannot be opened, or it is not valid UTF-8. Save it as UTF-8. |
| `the top level must be a JSON object` | The file must be `{ ... }` |
| `unknown top-level key` | Only `configVersion` and `keyAdapters` are allowed |
| `"configVersion" is missing` / `must be the integer 1` | Add `"configVersion": 1` |
| `"keyAdapters" is missing` / `must be an array` | Add `"keyAdapters": [ ... ]` |
| `keyAdapters[i] has unknown key` | Only `component`, `keyField`, `tableField`, `table`, `fallbackKeyField` |
| `must be a string` / `must not be an empty string` | Use a non-empty string, or `null` / leave it out for optional fields |
| `sets both "tableField" and "table"` | Use only one of them |
| `Component type "…" was not found` | The class is not loaded, the name is misspelled, or it is not a `Component`. Check the name and namespace. |
| `Component name "…" is ambiguous` | The short name matches several classes. Use the full name with namespace. |
| `both resolve to type` | Two entries point to the same class. Merge them. |
| `is not an instance field` | The field name is wrong, or it is a property. Use a field. |
| `only string and integer fields are supported` | Change the field type, or point to another field |

## 8. Viewer

`viewer/loccapture-viewer.html` in the GitHub repository. One HTML file, no install. It is **not** included in the Unity package installed from the Git URL, so the developer must download it separately:

- Open `https://github.com/abolabs-dev/loccapture/blob/v0.1.2/viewer/loccapture-viewer.html` and click **Download raw file**, or clone the repository.
- Save the file anywhere on the computer and double-click it.

Tested in Chrome. Edge uses the same engine and may work, but has not been tested. Choose a capture folder or drop it on the page. Choosing a parent folder loads all captures inside it. It runs offline under a strict Content Security Policy and makes no network requests. It accepts only `specVersion` `"0.1"`.

## 9. Demo sample

Package Manager > LocCapture > Samples > Demo > Import.

- `LocCaptureDemo_Legacy`: `UnityEngine.UI.Text` only.
- `LocCaptureDemo_Full`: needs TextMeshPro Essential Resources and the Localization package. Run **Tools > LocCapture Demo > Set Up Localization** once.
- The demo writes its own `loccapture.config.json` to `persistentDataPath/LocCapture/` if none exists. If a different file already exists, it is not overwritten, and a warning is shown.
- **Tools > LocCapture Demo > Check Demo Scenes** checks the demo scenes.

## 10. Troubleshooting checklist

| Symptom | Check |
|---|---|
| F12 does nothing, no button | Is this a release build? LocCapture exists only in the Editor and Development Builds. |
| F12 does nothing, button visible | With the Input System, click the Game view first so it has focus. Or click the button. |
| `capture failed` mentions World Space | A World Space canvas has no usable camera (no event camera and no main camera). Set the canvas's Event Camera. |
| `capture failed` mentions configuration | See section 7, "Config errors". |
| `capture failed` mentions duplicate id | Two nodes got the same path. Report this as a bug with the hierarchy. |
| A text is missing | Is it uGUI? Is the GameObject active, the component enabled, the Canvas enabled? |
| `key` is `null` | Is the key component on the same GameObject as the text? Is the field name right? Is the field empty at capture time? Is there a config file at all? |
| `screen_notext.png` missing | Some text could not be hidden. The Console message after `capture written to` gives the reason. |
| The two screenshots differ outside the text | Content that moves while paused (particles, video, unscaled-time shaders). Expected. |
| Node indices change between runs | Your game may create a root object named `LocCapture`, or same-named objects are created in a different order. |

## 11. Privacy

No network code. Files are written only under `Application.persistentDataPath`. Captures contain screenshots and text of the game, so handle them as confidential material.
