# LocCapture Capture Format — Specification v0.1 (Draft)

> **Status:** Draft. Version 0.x is not stable. Any 0.x release may change or remove anything. The format becomes stable at 1.0.
>
> **Files:**
> - This document: `spec/capture-format-v0.1.md`
> - JSON Schema: `spec/capture-v0.1.schema.json`
> - Example: `spec/examples/sample-v0.1/` — a complete capture directory (`capture.json`, `screen_full.png`, `screen_notext.png`) captured from the LocCapture demo scene in a Windows Development Build. Not every optional field appears in it.

---

## 1. Introduction

LocCapture captures the UI text that a game shows on screen at runtime, so that localization tools can check translations in context. One capture contains:

- every text node on screen (text, key, position, style, overflow behavior),
- a screenshot with the text (`full`),
- optionally, a second screenshot taken right after it in the same paused state, with the text hidden (`noText`).

This document defines the files that a capture writes. A program that writes captures is a **producer** (for example, the LocCapture Unity package). A program that reads them is a **consumer** (a viewer, a localization platform, a script).

The format is tool-neutral. Anyone may write a producer or a consumer.

## 2. Conventions

- The key words **MUST**, **MUST NOT**, **SHOULD**, **SHOULD NOT** and **MAY** are used as described in RFC 2119.
- JSON follows RFC 8259. Files are UTF-8 without a BOM. Numbers MUST NOT be `NaN` or `Infinity`.
- Field names are `camelCase`.
- "Pixel" always means a pixel of the `full` screenshot, unless stated otherwise (see §7).
- Sections marked *(Unity)* apply only to Unity producers. Appendix A is informative.

## 3. Capture directory

Each capture is one directory:

```
<capture-dir>/
├── capture.json        required
├── screen_full.png     required
└── screen_notext.png   optional
```

- Producers SHOULD name the directory `<UTC time>_<scene>`, for example `20261201T073012Z_Shop`. Characters that are not allowed in file names MUST be replaced with `_`.
- Consumers MUST NOT read any information from the directory name. All information is in `capture.json`.
- Image file names are given in `capture.json` (`images`). Consumers MUST use those names and MUST NOT assume the default names above.
- The directory MAY contain other files (for example debug output). Consumers MUST ignore files that `capture.json` does not reference.

## 4. `capture.json` — top level

| Field | Type | Required | Description |
|---|---|---|---|
| `specVersion` | string | yes | Format version, `"MAJOR.MINOR"`. For this document: `"0.1"`. See §14. |
| `tool` | object | yes | `{ "name", "version" }` of the producer. Example: `{ "name": "LocCapture", "version": "0.1.0" }`. |
| `engine` | object | yes | `{ "name", "version" }`. `name` is lower case, e.g. `"unity"`. `version` is the engine's own version string, e.g. `"2022.3.21f1"`. |
| `app` | object | yes | See §4.1. |
| `capturedAt` | string | yes | Capture time in UTC, RFC 3339 with `Z`, e.g. `"2026-12-01T07:30:12Z"`. Fractional seconds are allowed. |
| `label` | string \| null | no | A name for this screen entered by the person who captured it, e.g. `"Shop - item list"`. |
| `session` | object \| null | no | See §4.2. |
| `scenes` | object | yes | See §4.5. |
| `locale` | object \| null | yes | The language the game was showing. See §4.3. `null` if unknown. |
| `screen` | object | yes | See §4.4. |
| `images` | object | yes | See §12. |
| `nodes` | array | yes | Text nodes. See §5. May be empty. |
| `extensions` | object | no | See §13. |

### 4.1 `app`

| Field | Type | Required | Description |
|---|---|---|---|
| `name` | string | yes | Product name. *(Unity)* `Application.productName`. |
| `version` | string | yes | App version. *(Unity)* `Application.version`. |
| `platform` | string | yes | Platform identifier. *(Unity)* the `RuntimePlatform` name, e.g. `"WindowsPlayer"`, `"Android"`, `"WindowsEditor"`. Open set. |
| `runMode` | string | yes | `"editor"` (play mode in the editor) or `"player"` (a built app). |

### 4.2 `session`

Groups captures taken in one run of the app.

| Field | Type | Required | Description |
|---|---|---|---|
| `id` | string | yes | Random UUID created once when the app starts. Lower case. |
| `sequence` | integer | yes | 1 for the first capture in the session, then 2, 3, … |

### 4.3 `locale`

| Field | Type | Required | Description |
|---|---|---|---|
| `code` | string | yes | Language code as the game uses it, e.g. `"ja"`, `"zh-Hans"`, `"en-US"`. Producers SHOULD use BCP 47 when the game does. |
| `source` | string | yes | Where the code came from: `"unity-localization"`, `"config"`, or an adapter ID (§8.2). |

Producers MUST NOT fill `locale` with the operating system language. If the game language is not known, `locale` is `null`. *(Unity)* `Application.systemLanguage` MAY be written to `extensions` instead.

### 4.4 `screen`

| Field | Type | Required | Description |
|---|---|---|---|
| `width` | integer | yes | Width of the rendered screen in device pixels. |
| `height` | integer | yes | Height of the rendered screen in device pixels. |
| `dpi` | number \| null | yes | Screen DPI. `null` if unknown. *(Unity)* `Screen.dpi` returns 0 when unknown; write `null`. |
| `safeArea` | rect \| null | no | Safe area, converted to pixel coordinates (§7). |

`screen` describes the device. Node coordinates always refer to the `full` image, which can have a different size (§7.3).

### 4.5 `scenes`

| Field | Type | Required | Description |
|---|---|---|---|
| `active` | string | yes | Scene segment (§11.1) of the active scene, e.g. `"Shop[0]"`. |
| `loaded` | array | yes | One entry per loaded scene that nodes can come from. Each entry is `{ "segment", "name", "path" }`. |

- `segment` is the scene's first path segment as defined in §11.1, e.g. `"Shop[0]"`.
- `name` is the scene name.
- `path` is the scene's asset path if available (*(Unity)* `Scene.path`, e.g. `"Assets/Scenes/Shop.unity"`), otherwise `null`.
- *(Unity)* If any node lives in the `DontDestroyOnLoad` scene, that scene is listed too, with `path: null`.

## 5. Nodes

One entry per text component on screen. A node is one text component, not one GameObject or one key.

| Field | Type | Required | Description |
|---|---|---|---|
| `id` | string | yes | Stable ID. See §11. |
| `path` | string | yes | Hierarchy path with indices. See §11. |
| `component` | string | yes | Engine type name of the text component. *(Unity)* full type name, e.g. `"UnityEngine.UI.Text"`, `"TMPro.TextMeshProUGUI"`, or a subclass name. |
| `text` | string | yes | The text currently assigned to the component, exactly as stored (including rich text tags). May be `""`. |
| `key` | object \| null | yes | Localization key. See §8. `null` if no key was found. |
| `rect` | rect | yes | Text box in pixels. See §7. |
| `corners` | point[4] \| null | no | The four corners of the text box in pixels (§7.2). |
| `pxPerUnit` | number | yes | Pixels per one local UI unit. See §10.1. |
| `overflow` | string | yes | `"visible"`, `"clip"`, `"ellipsis"` or `"shrink"`. See §9. |
| `style` | object | yes | See §10. |
| `canvas` | object | no | See §5.2. |
| `native` | object | no | Raw component settings, for information. See §5.3. |
| `extensions` | object | no | See §13. |

### 5.1 Which nodes are captured

The order of `nodes` SHOULD follow draw order, back to front (best effort). Consumers MUST NOT require exact draw order.

Nodes MAY be off screen, covered by other UI, clipped by a mask, or fully transparent. Producers do not judge visibility. Consumers that need visibility compute it from `rect`, the images, or their own rules.

*(Unity)* A producer MUST capture every text component that meets all of:

1. It is a `UnityEngine.UI.Text`, or a `TMPro.TMP_Text` subclass that renders through a uGUI Canvas (e.g. `TextMeshProUGUI`), or a subclass of either.
2. Its GameObject is active in the hierarchy and the component is enabled.
3. It belongs to an enabled Canvas.
4. It is not part of the producer's own UI.

Other text systems (UI Toolkit, third-party UI frameworks, 3D text) are out of scope for v0.1. Producers MAY add them through adapters; they MUST still produce nodes that follow this document.

### 5.2 `canvas`

| Field | Type | Required | Description |
|---|---|---|---|
| `path` | string | yes | Path (§11) of the root canvas that draws this node. |
| `renderMode` | string | yes | `"screenSpaceOverlay"`, `"screenSpaceCamera"` or `"worldSpace"`. |
| `sortingLayer` | string \| null | no | Sorting layer name. |
| `sortingOrder` | integer \| null | no | Sorting order. |

### 5.3 `native`

A free-form object with the component's own settings, using the engine's names and enum names as strings (e.g. `"overflowMode": "Ellipsis"`). It lets consumers see details that the normalized fields (§9, §10) leave out.

`native` is informational. Its content is not part of the format contract and can change between producer versions. Consumers SHOULD prefer normalized fields.

## 6. Units at a glance

| Data | Unit |
|---|---|
| `rect`, `corners`, `screen.safeArea` | Pixels of the `full` image, origin top-left (§7) |
| `screen.width`, `screen.height` | Device pixels |
| `fontSize`, `autoSize` | Local UI units; multiply by `pxPerUnit` for pixels (§10.1) |
| `lineSpacing`, `characterSpacing` | The unit given in the field (`multiplier` or `em100`); not converted with `pxPerUnit` (§10) |
| `color` | `#RRGGBBAA`, sRGB |
| `capturedAt` | UTC, RFC 3339 |

## 7. Coordinates

### 7.1 Coordinate space

- Origin: top-left corner of the `full` image.
- X grows to the right. Y grows downward.
- Unit: one pixel of the `full` image.
- Values are numbers and MAY be fractional. Producers SHOULD round to 2 decimal places.
- Values MAY be negative or beyond the image size when a node is partly or fully off screen.

*(Unity)* Unity screen coordinates have the origin at the bottom-left. Producers MUST convert: `y_top = imageHeight − y_unity`.

### 7.2 `rect` and `corners`

A **rect** is `{ "x", "y", "w", "h" }`. `x`, `y` are the top-left corner; `w`, `h` are the width and height, `≥ 0`.

`rect` is the **text box**: the area the component lays text out in. It is not the area the glyphs actually cover. *(Unity)* This is the `RectTransform` rectangle of the text component, projected to the screen. TextMeshPro margins are not subtracted (they are in `native`).

If the text box is rotated, skewed or seen in perspective, `rect` is the axis-aligned bounding box of the four projected corners. In that case producers SHOULD also write `corners`.

`corners` is an array of four points `[x, y]`, in this order: top-left, top-right, bottom-right, bottom-left, as seen in the component's own (unrotated) orientation.

### 7.3 Image size differs from screen size

If the `full` image is larger or smaller than `screen` (for example a supersampled screenshot), producers MUST scale all coordinates to the `full` image. The `noText` image MUST have the same size as `full` (§12), so the same coordinates apply to both.

## 8. Keys

### 8.1 `key` object

| Field | Type | Required | Description |
|---|---|---|---|
| `source` | string | yes | Which adapter found the key. See §8.2. |
| `table` | string \| null | yes | Table, collection or namespace name, if known. Otherwise `null`. |
| `tableId` | string \| null | no | Internal ID of the table (e.g. a GUID), if the system has one. |
| `entry` | string | yes | The key inside the table. Never empty. |
| `entryId` | string \| null | no | Numeric or internal ID of the entry, as a decimal string, if the system has one. |
| `raw` | string | yes | The entry reference as read from the component before any processing. Used for debugging. May equal `entry`. |

Rules:

- Producers MUST NOT join `table` and `entry` into one string. How a consumer matches a key to its own string IDs is up to the consumer.
- Numeric key values are written as decimal strings.
- A node has at most one key. If several adapters match, the first adapter in the producer's configured order wins.
- `key: null` only means no adapter found a key. It does not mean the text is hard-coded.
- The text a component shows can differ from the source string of its key (formatting, variables, plurals). This is normal.

### 8.2 Key sources

| `source` | Meaning |
|---|---|
| `"unity-localization"` | *(Unity)* Unity Localization package. See §8.3. |
| `"config"` | Read from a component field named in the producer's configuration file (component type + field name). `table` is `null` unless the configuration also names a table field or a fixed table name. |
| `<adapter ID>` | Any other adapter. The ID MUST be a reverse domain name owned by the author, e.g. `"com.example.mykit"`. |

The format of the producer's configuration file is defined by the producer, not by this document.

### 8.3 *(Unity)* Unity Localization package

A `LocalizedString` refers to a string table collection (by name or by GUID) and to an entry (by key name or by numeric Key ID). Producers write:

| Field | Value |
|---|---|
| `table` | The string table collection name. `null` if the name cannot be resolved at capture time (for example, the table is referenced by GUID and is not loaded yet). |
| `tableId` | The collection's GUID as 32 lower-case hex digits, no dashes, no `GUID:` prefix. MUST be written whenever the GUID is known, whether the reference uses the name or the GUID. |
| `entry` | The entry key name. If only the Key ID can be resolved, the Key ID as a decimal string. |
| `entryId` | The Key ID as a decimal string, if known. |
| `raw` | The entry reference as stored: the key name, or `"id:<Key ID>"` when the reference uses the Key ID. |

Rules:

- At least one of `table` and `tableId` MUST be non-null. If the producer knows neither, the node's `key` MUST be `null`.
- Key IDs are only unique inside one table. Two keys with the same `entry` in different tables are **different keys**.
- An entry is an **unresolved Key ID** when `raw` is `"id:<n>"` and `entry` equals `entryId`. Otherwise `entry` is a **resolved name**.

**Matching two Unity Localization keys.** Consumers MUST decide in two steps, and treat the keys as matched only if both steps confirm a match:

1. **Same table?** If both keys have a non-null `tableId`, compare `tableId`. Otherwise, if both keys have a non-null `table`, compare `table`. Otherwise the table cannot be confirmed.
2. **Same entry?** Only after step 1 confirms the same table. If both keys have a non-null `entryId`, compare `entryId`. Otherwise, if both entries are resolved names, compare `entry`. Otherwise the entry cannot be confirmed.

If either step cannot be confirmed, the keys MUST be treated as **not matched**. Examples: one key has only `tableId` and the other only `table`; one entry is an unresolved Key ID and the other has only a name. Consumers MUST NOT match keys by `entry` alone.

## 9. Overflow

`overflow` describes what the component does when the text does not fit in the text box. It is a closed set of four values:

| Value | Meaning |
|---|---|
| `"visible"` | Text that does not fit is still drawn outside the text box. |
| `"clip"` | Text that does not fit is cut off or hidden (no ellipsis). |
| `"ellipsis"` | Text that does not fit is cut and an ellipsis (…) is shown. |
| `"shrink"` | The font size is reduced automatically to fit, within a size range. |

Rules:

- If automatic font sizing is on, the value is `"shrink"`, whatever the other settings are.
- Otherwise the value describes the **vertical** behavior (what happens to lines that do not fit).
- Settings that do not map exactly are mapped to the nearest value. The original settings SHOULD be written to `native`.
- *(Unity)* Mapping tables are in Appendix A.

## 10. Style

| Field | Type | Required | Description |
|---|---|---|---|
| `font` | object | yes | `{ "name": string, "assetPath": string \| null, "guid": string \| null }`. `assetPath` and `guid` are usually only available in the editor. |
| `fontSize` | number | yes | The font size used for this capture, in local UI units (§10.1). With auto size, this is the size actually chosen. |
| `autoSize` | object \| null | yes | `{ "min": number, "max": number }` in local UI units when auto size is on; otherwise `null`. |
| `fontStyle` | string[] | yes | Any of `"bold"`, `"italic"`, `"underline"`, `"strikethrough"`, `"upperCase"`, `"lowerCase"`, `"smallCaps"`. Empty array for normal text. |
| `align` | object | yes | `{ "horizontal", "vertical" }`. See below. |
| `wrap` | boolean | yes | `true` if text wraps onto new lines at the box edge. |
| `lineSpacing` | object | yes | `{ "value": number, "unit": string }`. See below. |
| `characterSpacing` | object \| null | yes | `{ "value": number, "unit": "em100" }`, or `null` if the component has no such setting. |
| `color` | string | yes | Component color as `#RRGGBBAA`, upper case, sRGB. Does not include parent transparency, gradients or effects. |
| `richText` | boolean | yes | `true` if rich text tags in `text` are interpreted. |

`align.horizontal`: `"left"`, `"center"`, `"right"`, `"justified"`, `"flush"`, `"geometry"`.
`align.vertical`: `"top"`, `"middle"`, `"bottom"`, `"baseline"`, `"midline"`, `"capline"`.

`lineSpacing.unit`:

- `"multiplier"` — `value` multiplies the font's normal line height (1 = normal). *(Unity)* `UnityEngine.UI.Text`.
- `"em100"` — `value` is extra space added to the normal line height, in hundredths of an em (0 = normal). *(Unity)* TextMeshPro.

`characterSpacing` uses `"em100"` only.

These units are relative to the font, not lengths in local UI units. They are kept in their own unit and MUST NOT be converted with `pxPerUnit`. Converting them to pixels needs font metrics and is left to consumers.

### 10.1 `pxPerUnit`

`fontSize` and `autoSize` are in the component's **local UI units**, not pixels. `pxPerUnit` converts them:

```
font size in pixels = fontSize × pxPerUnit
```

`pxPerUnit` is the number of `full`-image pixels per one local unit, measured **at the center of the text box**, along the box's **local vertical axis**: take two local points one unit apart on that axis, centered on the box center, project both to the `full` image, and use the pixel distance between them. *(Unity)* This includes the Canvas scale factor (Canvas Scaler) and all parent scales.

Because it is measured on the vertical axis, `pxPerUnit` is only for the font size, the auto size range, and other local lengths along the vertical axis. It MUST NOT be used for lengths along the local horizontal axis (for example left and right margins): when the horizontal and vertical scales differ, the result would be wrong. Consumers that need horizontal sizes in pixels use `rect` or `corners`.

For a box seen in perspective, the scale changes across the box. The value at the center is the one written; consumers MUST NOT assume it holds at the edges.

## 11. IDs and paths

### 11.1 `path`

`path` identifies a node's place in the scene hierarchy:

```
<scene>[<s>]/<name>[<i>]/<name>[<i>]/…
```

**Scene segment `<scene>[<s>]`:**

- `<scene>` is the scene name. *(Unity)* Objects moved with `DontDestroyOnLoad` use the scene name `DontDestroyOnLoad`.
- `<s>` is the scene's index among the **loaded scenes with exactly the same name**, counted from 0 in load order (*(Unity)* the order of `SceneManager.GetSceneAt`). Scenes with other names do not affect it.
- This separates two different scenes that share a name (different asset paths), and two copies of the same scene loaded at the same time. The first is `Shop[0]`, the second `Shop[1]`. `scenes.loaded` (§4.5) shows which asset path each segment belongs to.
- A scene that is unloaded and loaded again, with no other same-named scene loaded, is `[0]` again.

**Object segments `<name>[<i>]`:**

- One segment per object, from the scene root down to the object that holds the text component.
- `<i>` is the object's index among its **siblings with exactly the same name**, counted from 0 in hierarchy order. Siblings with other names do not affect it. For root objects, the siblings are the other root objects of the same scene.

**Escaping:** in scene and object names, these characters are escaped with a backslash: `\` → `\\`, `/` → `\/`, `[` → `\[`, `]` → `\]`.

Example: two list items both named `Item(Clone)` give
`Shop[0]/Canvas[0]/ItemList[0]/Item(Clone)[0]/BuyButton[0]/Label[0]` and
`Shop[0]/Canvas[0]/ItemList[0]/Item(Clone)[1]/BuyButton[0]/Label[0]`.

*(Unity)* A GameObject can hold only one text component, so `path` is unique within a capture.

### 11.2 `id`

```
id = first 16 hex characters of SHA-256( UTF-8 bytes of path )
```

Lower case hex. Example: `path` `Shop[0]/Canvas[0]/Header[0]/Title[0]` → `id` `e725ceaa2bcb6ff7`.

- `id` MUST be unique within a capture. A producer that finds a duplicate MUST stop and report an error rather than write the file.
- The same node on the same screen gets the same `id` in every capture, as long as its path does not change.
- `id` changes when an object or a parent is renamed or moved, when a same-named sibling before it is added or removed, or when same-named scenes are loaded in a different order.
- Consumers MUST treat `id` as opaque. They MAY recompute it from `path` to check it.

**An `id` identifies a position, not content.** Games often reuse UI objects: a list keeps a few item objects and fills them with different data as the player scrolls or the list changes. The same `id` can then show a different text and a different key in a later capture. Consumers MUST NOT carry a previous binding (for example "this node is key X") over to a new capture by `id` alone. They MUST read `key` from each capture, and SHOULD also compare `text`.

## 12. Images

`images`:

| Field | Type | Required | Description |
|---|---|---|---|
| `full` | image | yes | Screenshot with all UI and text. |
| `noText` | image \| null | yes | Screenshot taken right after `full`, in the same paused state, with the text of every node hidden. `null` if not produced. |

An **image** is `{ "file": string, "width": integer, "height": integer }`. `file` is a file name in the capture directory (no folders).

Rules:

- Images are PNG, sRGB.
- `full` shows the screen as the player sees it, without the producer's own UI.
- Producers MUST pause the game and capture `full` and `noText` one after the other while the game stays in that same paused state.
- `noText` MUST have the same width and height as `full`.
- In `noText`, the glyphs of **every** node in `nodes` are hidden, including their outlines, shadows and other text effects. All other UI and the scene stay as they are.
- If, in a capture, the producer cannot hide all of them, it MUST write `noText: null` for that capture and MUST NOT write a partly cleaned image.
- Content that keeps changing while the game is paused (some particles, video, shaders using unscaled time) can still differ between the two images, so consumers MUST NOT assume that non-text pixels are identical.

## 13. Extensions and unknown fields

**Extensions.** Producers that need more data put it in `extensions`, at the top level or on a node. Each key MUST be a reverse domain name owned by the author (e.g. `"com.example.mykit"`); the value can be any JSON value.

```json
"extensions": {
  "com.example.mykit": { "systemLanguage": "Japanese" }
}
```

**Producers** MUST NOT write fields that are not defined by the `specVersion` they declare, except inside `extensions`.

**Consumers** MUST ignore fields they do not know, and MUST ignore extensions they do not understand.

**Schema.** Each spec version has its own JSON Schema (`capture-vMAJOR.MINOR.schema.json`). The schema is strict: it rejects undefined fields. To validate a file, use the schema of the file's `specVersion`. Consumers that only read a file do not need to validate it.

## 14. Versioning

`specVersion` is `"MAJOR.MINOR"`.

**From 1.0:**

- A **minor** version only adds things: new optional fields, new values for open sets (`app.platform`, `key.source`, `locale.source`, `engine.name`), new extension rules. A 1.x consumer can read any 1.y file by ignoring unknown fields.
- A **major** version is needed for anything else: removing or renaming a field, changing a field's meaning or type, making an optional field required, adding a value to a closed set (`overflow`, `canvas.renderMode`, `app.runMode`, `align`, `fontStyle`, `lineSpacing.unit`).
- Consumers MUST reject a file whose major version they do not support.

**Before 1.0 (0.x):** no compatibility promise. Consumers SHOULD accept only the exact 0.x versions they were written for.

## 15. Validation

`spec/capture-v0.1.schema.json` (JSON Schema draft 2020-12) checks structure, types and value sets, including the Unity Localization table rule (§8.3). Some rules cannot be expressed in the schema and must be checked separately:

- `id` matches `path` (§11.2) and is unique in the file.
- Every node's scene segment is listed in `scenes.loaded` (§4.5).
- `noText` has the same size as `full` (§12).
- The referenced image files exist and have the sizes given in `images`.

The example directory `spec/examples/sample-v0.1/` passes the schema and all of the checks above.

---

## Appendix A. Unity mapping (informative)

### A.1 Overflow — `UnityEngine.UI.Text`

| `resizeTextForBestFit` | `verticalOverflow` | `overflow` |
|---|---|---|
| `true` | any | `shrink` |
| `false` | `Truncate` | `clip` |
| `false` | `Overflow` | `visible` |

`horizontalOverflow` (`Wrap` / `Overflow`) does not change `overflow`. It is reflected in `style.wrap` (`Wrap` → `true`) and kept in `native`.

### A.2 Overflow — TextMeshPro

| `enableAutoSizing` | `overflowMode` | `overflow` |
|---|---|---|
| `true` | any | `shrink` |
| `false` | `Overflow` | `visible` |
| `false` | `Ellipsis` | `ellipsis` |
| `false` | `Masking` | `clip` |
| `false` | `Truncate` | `clip` |
| `false` | `ScrollRect` | `visible` |
| `false` | `Page` | `clip` |
| `false` | `Linked` | `clip` |

Notes: `ScrollRect` lets text extend beyond the box so that a scroll view can show it; it is not cut. `Page` shows one page at a time. `Linked` moves extra text to another component; for this box, the extra text is not shown.

### A.3 Alignment

| Unity | `align.horizontal` / `align.vertical` |
|---|---|
| `TextAnchor.UpperLeft` … `LowerRight` | `left` / `center` / `right` × `top` / `middle` / `bottom` |
| TMP horizontal `Left`, `Center`, `Right`, `Justified`, `Flush`, `Geometry` | `left`, `center`, `right`, `justified`, `flush`, `geometry` |
| TMP vertical `Top`, `Middle`, `Bottom`, `Baseline`, `Geometry`, `Capline` | `top`, `middle`, `bottom`, `baseline`, `midline`, `capline` |

### A.4 Wrapping

- `UnityEngine.UI.Text`: `horizontalOverflow == Wrap` → `wrap: true`.
- TextMeshPro: word wrapping enabled (`textWrappingMode` not `NoWrap`, or `enableWordWrapping` in older versions) → `wrap: true`.

### A.5 Font style

- `UnityEngine.UI.Text` `FontStyle`: `Bold` → `["bold"]`, `Italic` → `["italic"]`, `BoldAndItalic` → `["bold", "italic"]`.
- TextMeshPro `FontStyles` flags map one to one to the names in §10. Flags with no match (e.g. `Highlight`, `Superscript`) are left out of `fontStyle` and kept in `native`.
