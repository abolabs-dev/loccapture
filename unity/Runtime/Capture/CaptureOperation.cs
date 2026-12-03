#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Generic;
using LocCapture.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace LocCapture.Capture
{
    /// <summary>Outcome of one capture.</summary>
    internal sealed class CaptureResult
    {
        public bool Succeeded { get; set; }
        /// <summary>Full path of the capture directory when the capture succeeded.</summary>
        public string Directory { get; set; }
        /// <summary>Reason when the capture failed.</summary>
        public string Error { get; set; }
    }

    /// <summary>Session id and sequence (rule I-5).</summary>
    internal static class LocCaptureSession
    {
        private static string _id;

        /// <summary>Lower-case UUID created on first use, unchanged for the rest of the process.</summary>
        public static string Id => _id ?? (_id = Guid.NewGuid().ToString("D").ToLowerInvariant());

        /// <summary>Sequence number of the last successful capture (0 before the first one).</summary>
        public static int LastSequence { get; private set; }

        public static void Complete(int sequence)
        {
            LastSequence = sequence;
        }
    }

    /// <summary>
    /// The steps of one capture (rule C). Every step catches its own errors; <see cref="Restore"/> undoes
    /// every change made so far and is always called.
    /// </summary>
    internal sealed class CaptureOperation
    {
        private sealed class NodeEntry
        {
            public TextComponent Text;
            public CaptureNode Node;
            public NodeGeometry Geometry;
            public readonly List<int> Order = new List<int>();
            public bool Overlay;
            public int LayerValue;
            public int SortingOrder;
            public readonly List<CanvasRenderer> Renderers = new List<CanvasRenderer>();
        }

        private readonly Scene _dontDestroyOnLoadScene;
        private readonly List<NodeEntry> _nodes = new List<NodeEntry>();
        private readonly List<HiddenRenderer> _hidden = new List<HiddenRenderer>();

        private DateTime _startedAt;
        private ConfigKeyAdapters _config;
        private bool _paused;
        private float _savedTimeScale;
        private CapturedImage _full;
        private CapturedImage _noText;
        private string _noTextReason;
        private CaptureScenes _scenes;
        private CaptureScreen _screen;
        private string _activeSceneName;
        private string _error;

        public CaptureOperation(Scene dontDestroyOnLoadScene)
        {
            _dontDestroyOnLoadScene = dontDestroyOnLoadScene;
        }

        public bool Failed => _error != null;

        /// <summary>C-1, C-2: read the configuration, then pause.</summary>
        public bool Begin()
        {
            _startedAt = DateTime.UtcNow;
            try
            {
                _config = ConfigKeyAdapters.Load(LocCaptureSeams.ConfigSearchPaths());
            }
            catch (Exception e)
            {
                return Fail(e);
            }

            _savedTimeScale = Time.timeScale;
            Time.timeScale = 0f;
            _paused = true;
            return true;
        }

        /// <summary>C-3: collect the nodes and take the image with text.</summary>
        public bool CollectAndGrabFull()
        {
            try
            {
                Collect();
                _full = LocCaptureSeams.GrabScreenshot();
                CheckImage(_full, "screen_full");

                int screenWidth = Screen.width;
                int screenHeight = Screen.height;
                var space = new ScreenMapping.ImageSpace(screenWidth, screenHeight, _full.Width, _full.Height);
                foreach (NodeEntry entry in _nodes) ScreenMapping.Apply(entry.Node, entry.Geometry, space);

                float dpi = Screen.dpi;
                _screen = new CaptureScreen
                {
                    Width = screenWidth,
                    Height = screenHeight,
                    Dpi = dpi > 0f ? dpi : (double?)null,
                    SafeArea = space.ToImage(Screen.safeArea),
                };
                return true;
            }
            catch (Exception e)
            {
                return Fail(e);
            }
        }

        /// <summary>C-4, first half: hide the text of every node. Returns false when any node could not be hidden.</summary>
        public bool HideAll()
        {
            try
            {
                foreach (NodeEntry entry in _nodes)
                {
                    if (!LocCaptureSeams.HideNode(entry.Text.Graphic, entry.Renderers, _hidden))
                    {
                        _noTextReason = "the text of node '" + entry.Node.Path + "' could not be hidden";
                        return false;
                    }
                }
                return true;
            }
            catch (Exception e)
            {
                _noTextReason = "hiding the text failed: " + Describe(e);
                return false;
            }
        }

        /// <summary>C-4, second half: check that everything is still hidden, then take the image without text.</summary>
        public void VerifyHiddenAndGrabNoText()
        {
            try
            {
                foreach (HiddenRenderer hidden in _hidden)
                {
                    if (hidden.Renderer == null || hidden.Renderer.GetAlpha() != 0f)
                    {
                        _noTextReason = "a text renderer was visible again before the image without text was taken";
                        return;
                    }
                }
                _noText = LocCaptureSeams.GrabScreenshot();
                CheckImage(_noText, "screen_notext");
            }
            catch (Exception e)
            {
                _noText = null;
                Fail(e);
            }
        }

        /// <summary>C-5: write back every alpha and the time scale.</summary>
        public void Restore()
        {
            for (int i = _hidden.Count - 1; i >= 0; i--)
            {
                HiddenRenderer hidden = _hidden[i];
                try
                {
                    if (hidden.Renderer != null) hidden.Renderer.SetAlpha(hidden.OriginalAlpha);
                }
                catch (Exception e)
                {
                    Fail(e);
                }
            }
            _hidden.Clear();

            if (_paused)
            {
                Time.timeScale = _savedTimeScale;
                _paused = false;
            }
        }

        /// <summary>C-6, C-7: assemble, serialize and write; report the result in the console.</summary>
        public CaptureResult Finish()
        {
            if (!Failed)
            {
                try
                {
                    int sequence = LocCaptureSession.LastSequence + 1;
                    CaptureDocument document = Assemble(sequence);
                    byte[] json = CaptureJsonWriter.Serialize(document);
                    string root = LocCaptureSeams.OutputRoot();
                    string directory = CaptureOutput.Write(root, CaptureOutput.BaseName(_startedAt, _activeSceneName), json, _full, _noText);
                    LocCaptureSession.Complete(sequence);

                    string message = "LocCapture: capture written to " + directory;
                    if (_noText == null && _noTextReason != null) message += " (no image without text: " + _noTextReason + ")";
                    Debug.Log(message);
                    return new CaptureResult { Succeeded = true, Directory = directory };
                }
                catch (Exception e)
                {
                    Fail(e);
                }
            }

            Debug.LogError("LocCapture: capture failed: " + _error);
            return new CaptureResult { Succeeded = false, Error = _error };
        }

        // ------------------------------------------------------------------

        private void Collect()
        {
            var paths = new HierarchyPaths(_dontDestroyOnLoadScene);
            List<IKeyAdapter> keyAdapters = LocCaptureRegistry.KeyAdapters();

            var found = new List<TextComponent>();
            foreach (ITextSource source in LocCaptureRegistry.TextSources()) source.Find(found);

            bool anyInDontDestroyOnLoad = false;
            foreach (TextComponent text in found)
            {
                Graphic graphic = text.Graphic;
                if (graphic == null || !graphic.isActiveAndEnabled) continue;
                Canvas canvas = graphic.canvas;
                if (canvas == null || !canvas.isActiveAndEnabled) continue;
                Canvas root = canvas.rootCanvas;

                var entry = new NodeEntry { Text = text };
                string path = paths.PathOf(graphic.gameObject, entry.Order);
                string canvasPath = paths.PathOf(root.gameObject, null);
                if (paths.IsInDontDestroyOnLoad(graphic.gameObject)) anyInDontDestroyOnLoad = true;

                Camera camera = ScreenMapping.CameraFor(root, path);
                entry.Geometry = ScreenMapping.Measure(graphic.rectTransform, camera);

                TextStyleInfo style = text.ReadStyle();

                CaptureKey key = null;
                foreach (IKeyAdapter adapter in keyAdapters)
                {
                    key = adapter.GetKey(graphic);
                    if (key != null) break;
                }
                JsonValue record = _config?.Apply(graphic, ref key);

                JsonValue native = style.Native ?? JsonValue.NewObject();
                if (record != null)
                {
                    foreach (KeyValuePair<string, JsonValue> member in record.Members) native.Add(member.Key, member.Value);
                }

                entry.Node = new CaptureNode
                {
                    Id = CapturePath.ComputeId(path),
                    Path = path,
                    Component = graphic.GetType().FullName,
                    Text = text.Text,
                    Key = key,
                    Overflow = style.Overflow,
                    Style = style.Style,
                    Canvas = new CaptureCanvas
                    {
                        Path = canvasPath,
                        RenderMode = ScreenMapping.RenderModeName(root.renderMode),
                        SortingLayer = root.sortingLayerName,
                        SortingOrder = root.sortingOrder,
                    },
                    Native = native,
                };
                entry.Overlay = root.renderMode == RenderMode.ScreenSpaceOverlay;
                entry.LayerValue = SortingLayer.GetLayerValueFromID(root.sortingLayerID);
                entry.SortingOrder = root.sortingOrder;
                text.GetRenderers(entry.Renderers);
                _nodes.Add(entry);
            }

            _nodes.Sort(CompareDrawOrder);

            Scene active = SceneManager.GetActiveScene();
            string activeSegment = paths.SegmentOf(active);
            if (activeSegment == null) throw new LocCaptureException("The active scene '" + active.name + "' is not among the loaded scenes.");
            _activeSceneName = active.name ?? "";

            var loaded = new List<CaptureLoadedScene>();
            for (int i = 0; i < paths.Scenes.Count; i++)
            {
                Scene scene = paths.Scenes[i];
                loaded.Add(new CaptureLoadedScene
                {
                    Segment = paths.SceneSegment(i),
                    Name = scene.name ?? "",
                    Path = string.IsNullOrEmpty(scene.path) ? null : scene.path,
                });
            }
            if (anyInDontDestroyOnLoad)
            {
                loaded.Add(new CaptureLoadedScene
                {
                    Segment = paths.DontDestroyOnLoadSegment,
                    Name = HierarchyPaths.DontDestroyOnLoadName,
                    Path = null,
                });
            }
            _scenes = new CaptureScenes { Active = activeSegment, Loaded = loaded };
        }

        private static int CompareDrawOrder(NodeEntry a, NodeEntry b)
        {
            int c = a.Overlay.CompareTo(b.Overlay); // Overlay last
            if (c != 0) return c;
            c = a.LayerValue.CompareTo(b.LayerValue);
            if (c != 0) return c;
            c = a.SortingOrder.CompareTo(b.SortingOrder);
            if (c != 0) return c;
            return HierarchyPaths.CompareOrder(a.Order, b.Order);
        }

        private CaptureDocument Assemble(int sequence)
        {
            var nodes = new List<CaptureNode>(_nodes.Count);
            foreach (NodeEntry entry in _nodes) nodes.Add(entry.Node);

            return new CaptureDocument
            {
                SpecVersion = LocCaptureInfo.SpecVersion,
                Tool = new CaptureNameVersion { Name = LocCaptureInfo.ToolName, Version = LocCaptureInfo.ToolVersion },
                Engine = new CaptureNameVersion { Name = "unity", Version = Application.unityVersion },
                App = new CaptureApp
                {
                    Name = Application.productName,
                    Version = Application.version,
                    Platform = Application.platform.ToString(),
                    RunMode = Application.isEditor ? "editor" : "player",
                },
                CapturedAt = _startedAt,
                Label = null,
                Session = new CaptureSession { Id = LocCaptureSession.Id, Sequence = sequence },
                Scenes = _scenes,
                Locale = null,
                Screen = _screen,
                Images = new CaptureImages
                {
                    Full = new CaptureImage { File = CaptureOutput.FullImageFile, Width = _full.Width, Height = _full.Height },
                    NoText = _noText == null
                        ? null
                        : new CaptureImage { File = CaptureOutput.NoTextImageFile, Width = _noText.Width, Height = _noText.Height },
                },
                Nodes = nodes,
            };
        }

        private static void CheckImage(CapturedImage image, string what)
        {
            if (image == null || image.Png == null || image.Png.Length == 0)
                throw new LocCaptureException("The " + what + " screenshot is empty.");
            if (image.Width <= 0 || image.Height <= 0)
                throw new LocCaptureException("The " + what + " screenshot has size " + image.Width + "x" + image.Height + ".");
        }

        private bool Fail(Exception e)
        {
            if (_error == null) _error = Describe(e);
            return false;
        }

        private static string Describe(Exception e)
        {
            return e is LocCaptureException ? e.Message : e.GetType().Name + ": " + e.Message;
        }
    }
}
#endif
