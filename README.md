# LocCapture

Capture UI text, keys, layout and screenshots from Unity games for localization QA.

**An open-source Unity tool from [abo.tools](https://abo.tools/?utm_source=github&utm_medium=readme&utm_campaign=loccapture)**, the game localization platform by Abo Labs. LocCapture is free under the MIT License, runs fully offline, and works on its own: no abo.tools account, sign-up or subscription needed.

> **Preview (0.x).** LocCapture works, but it is new. The output format and the behavior may still change before 1.0. Please read [Status](#status) before you use it in a real project.

## What it does

Press **F12** while your game is running. LocCapture saves:

- every active uGUI text component in the loaded scenes: the text, its localization key (when one can be found), where it is, its size and style, and what happens when the text is too long
- a screenshot **with** the text
- the same screenshot **without** the text, when all text can be hidden (only the text is hidden; the rest of the UI stays). If some text cannot be hidden, this screenshot is skipped and the capture still succeeds.

Text that is off screen, covered, masked or transparent is captured too. LocCapture does not decide what is visible; it records where each text box is, and tools can work that out.

Translators and reviewers can then see each string in its real place on the screen, check whether a longer translation still fits, and look up its key when the game provides one.

Why you may like it:

- **Easy to set up.** Add the package and press F12. No code to write for Unity's Localization package. For your own localization component, write one small JSON file.
- **Captures the real game.** It runs while the game runs, so it sees the screens your players see: menus, pop-ups, lists filled at runtime.
- **Visual context.** Every captured text comes with its box on the screenshot, so nobody has to guess where a string is used.
- **Works offline.** No account, no server, no internet connection.
- **Your data stays with you.** LocCapture only writes files to your own disk. It never uploads anything.
- **Not in your release build.** The code is compiled only in the Unity Editor and in Development Builds.
- **Open format.** The output is plain JSON and PNG, described in a public spec. Any tool can read it.

## Status

| | |
|---|---|
| Version | 0.1.2 (preview) |
| UI system | **uGUI only**: `UnityEngine.UI.Text` and TextMeshPro (`TextMeshProUGUI`). UI Toolkit, FairyGUI, NGUI and 3D text are not supported. |
| Unity version | Tested with Unity **6000.3.29f1** (Unity 6.3 LTS) and **2023.2.20f1**. Other versions may work but are not tested. |
| Platforms tested | Windows, in the Editor (Play Mode) and in Development Builds with the Mono and IL2CPP scripting backends. IL2CPP was tested with Unity 2023.2.20f1 and legacy `Text` only. macOS, mobile and consoles have not been tested yet. |
| Render pipelines tested | URP and the Built-in Render Pipeline |
| Optional packages | Unity Localization (tested with 1.5.14 and 1.4.5), Input System (tested with 1.20.1 and 1.7.0) or the old Input Manager, TextMeshPro |

The output format is version **0.1**. Before 1.0, any 0.x release may change it.

## Install

You need Git installed on your computer, because Unity downloads the package from GitHub.

1. In Unity, open **Window > Package Manager**.
2. Click **+** (top left) and choose **Add package from git URL...**
3. Paste this URL and click **Add**:

```
https://github.com/abolabs-dev/loccapture.git?path=/unity#v0.1.2
```

To update later, change `v0.1.2` at the end of the URL to the new version.

## Quick start

1. Open a scene that has uGUI text, and enter **Play Mode** (or run a **Development Build**).
2. Go to the screen you want to capture.
3. Press **F12**, or click the **LocCapture** button in the top-right corner of the game view.
4. Look at the Console. You will see a line like this:

```
LocCapture: capture written to <persistentDataPath>/LocCapture/20261202T160702Z_Shop
```

Each capture is one folder under `Application.persistentDataPath/LocCapture/`. On Windows this is usually `C:\Users\<you>\AppData\LocalLow\<Company Name>\<Product Name>\LocCapture\`.

```
20261202T160702Z_Shop/
├── capture.json        all text nodes
├── screen_full.png     screenshot with text
└── screen_notext.png   screenshot without text (only when all text could be hidden)
```

If `screen_notext.png` is missing, the Console line ends with `(no image without text: <reason>)`, and `images.noText` in `capture.json` is `null`.

While it captures, LocCapture pauses the game for a moment (`Time.timeScale = 0`), takes the screenshots, then puts everything back as it was. Its own button is not in the screenshots.

## View a capture

The viewer is a single HTML file. It is **not** part of the Unity package, so download it once:

1. Open [`viewer/loccapture-viewer.html`](https://github.com/abolabs-dev/loccapture/blob/v0.1.2/viewer/loccapture-viewer.html) on GitHub.
2. Click **Download raw file** (the download icon above the code) and save it anywhere on your computer.
3. Double-click the saved file. It opens in your browser.

Then choose a capture folder, or drop it on the page. You can also choose the whole `LocCapture` folder to switch between many captures.

The viewer has been tested in **Chrome**. Edge uses the same browser engine and may work, but it has not been tested yet.

The viewer shows the screenshot with a box around every text. Green boxes have a key; orange dashed boxes have no key. Click a box or a row to see the text, key, position, font size and overflow setting. The viewer runs fully offline and never sends anything over the network.

Ready to localize your game? [abo.tools](https://abo.tools/?utm_source=github&utm_medium=readme&utm_campaign=loccapture) brings AI-powered translation, translation memory, terminology management, and localization QA together in one workspace.

## Localization keys

LocCapture tries to find the localization key of every text, but not every text will have one. It reads keys only from the sources below. It **never** uses the text on the screen as a key. If it cannot find a key, it writes `"key": null`. This does not mean the text is hard-coded; it only means no key was found.

### Unity Localization package

If your texts use Unity's Localization package (a `LocalizeStringEvent` on the same GameObject as the text), keys are found automatically. Nothing to set up.

### Your own localization component

If your game uses its own component to set texts, tell LocCapture where the key is with a config file named `loccapture.config.json`:

```json
{
  "configVersion": 1,
  "keyAdapters": [
    { "component": "MyGame.UI.LocalizedText", "keyField": "key" },
    { "component": "TextKey", "keyField": "id", "table": "Common" }
  ]
}
```

| Field | Required | Meaning |
|---|---|---|
| `component` | yes | Your component's class name. Use the short name (`LocalizedText`) or the full name with namespace (`MyGame.UI.LocalizedText`). If the short name matches more than one class, use the full name. |
| `keyField` | yes | The field on that component that holds the key. |
| `tableField` | no | A field that holds the table (or file, or namespace) name. |
| `table` | no | A fixed table name for all keys of this component. Use `tableField` or `table`, not both. |
| `fallbackKeyField` | no | A second field to read when `keyField` is empty. |

Rules:

- The component must be on the **same GameObject** as the text.
- The fields can be public or private, but must be instance **fields** (not properties) of type `string` or an integer type.
- If several entries match one text, the first one in the list that gives a key wins. Unity Localization is checked before the entries in this file.
- The file must be valid JSON in UTF-8. Unknown or duplicate keys are errors. If the file has an error, the capture fails and the Console tells you why.

Where to put the file (the first one found is used):

1. `Application.persistentDataPath/LocCapture/loccapture.config.json`
2. `Assets/StreamingAssets/LocCapture/loccapture.config.json` (this one is included in your build)

## Demo

The package has a demo sample. In **Package Manager**, select **LocCapture**, open the **Samples** tab and click **Import** next to **Demo**.

- **Legacy** scene: uses only `UnityEngine.UI.Text`. Works in any project.
- **Full** scene: uses TextMeshPro and Unity Localization. You need the Localization package and the TMP Essential Resources. Then run **Tools > LocCapture Demo > Set Up Localization** once.

## Output format

The files are described in [`spec/capture-format-v0.1.md`](spec/capture-format-v0.1.md), with a JSON Schema in [`spec/capture-v0.1.schema.json`](spec/capture-v0.1.schema.json) and a real example in [`spec/examples/sample-v0.1/`](spec/examples/sample-v0.1/). The format does not depend on any platform. You can write your own tool to read it.

## Known limitations

- With the **Input System** package, the Game view must have focus to receive F12. Click the Game view once first, or use the on-screen button.
- A **World Space** canvas needs a camera. If LocCapture cannot find one, that capture fails and nothing is written.
- Content that keeps moving while the game is paused (some particles, videos, shaders that use unscaled time) can look different in the two screenshots.
- The language of the game is not detected yet: `locale` is always `null` in 0.1.
- If your game has its own `DontDestroyOnLoad` root object named `LocCapture`, the node paths in that scene get different index numbers.

## Privacy

LocCapture has no network code. It writes files only to `Application.persistentDataPath` on the machine where the game runs. Captures contain screenshots and text from your game, so treat them like any other unreleased game material.

## Help and contributing

Found a problem or have an idea? Please open an issue. See [CONTRIBUTING.md](CONTRIBUTING.md) for how to contribute code.

If you want an AI assistant to help you set up LocCapture, give it [AI-GUIDE.md](AI-GUIDE.md). It has everything in one file.

## About abo.tools

LocCapture is built and maintained by the team behind [abo.tools](https://abo.tools/?utm_source=github&utm_medium=readme&utm_campaign=loccapture).

abo.tools is an AI-powered game localization platform for game developers, translators and localization teams. It runs in your browser, and every project keeps its glossary, style and translation memory, so each update is faster than the last:

- **AI translation that knows your game.** Translations follow your project brief, glossary, style rules and character settings. Only new and changed lines are translated, and automatic checks flag missing terms and mismatched numbers.
- **Translation memory.** Earlier translations fill matching lines automatically and are reused in every update. TMX import is supported.
- **Terminology management.** Keep one glossary for the whole project. Import from Excel, CSV or TBX.
- **Human review.** Comprehensive review flags mistranslations, omissions and inconsistencies, and a person decides what to apply. Plus users can invite their own reviewers into a project.
- **Screenshot LQA.** Upload game screenshots, link localization keys, and preview translations in their visual context to spot potential text overflow.
- **Fits your pipeline.** The abo CLI pushes source text from your repository and pulls translations back. Supported formats include Unity XLIFF and Unity CSV.

You can sign up for free at [abo.tools](https://abo.tools/?utm_source=github&utm_medium=readme&utm_campaign=loccapture).

LocCapture does not connect to abo.tools and never sends it any data. The two can be used separately.

## License

LocCapture is released under the [MIT License](LICENSE).

The names "Abo Labs", "abo" and "abo.tools" and their logos are not covered by the MIT License.
