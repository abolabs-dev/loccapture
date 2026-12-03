#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Generic;

namespace LocCapture.Core
{
    // Data model of capture.json (spec §4 - §13).
    // Field comments give the JSON name. Optional fields that are null are left out of the output;
    // required fields that are null are written as null (see CaptureJsonWriter).

    /// <summary>Top level (§4).</summary>
    internal sealed class CaptureDocument
    {
        public string SpecVersion { get; set; }          // specVersion
        public CaptureNameVersion Tool { get; set; }     // tool
        public CaptureNameVersion Engine { get; set; }   // engine
        public CaptureApp App { get; set; }              // app
        public DateTime CapturedAt { get; set; }         // capturedAt, Kind must be Utc
        public string Label { get; set; }                // label (optional)
        public CaptureSession Session { get; set; }      // session (optional)
        public CaptureScenes Scenes { get; set; }        // scenes
        public CaptureLocale Locale { get; set; }        // locale (required, may be null)
        public CaptureScreen Screen { get; set; }        // screen
        public CaptureImages Images { get; set; }        // images
        public List<CaptureNode> Nodes { get; set; }     // nodes
        public JsonValue Extensions { get; set; }        // extensions (optional, object)
    }

    /// <summary><c>tool</c> and <c>engine</c>.</summary>
    internal sealed class CaptureNameVersion
    {
        public string Name { get; set; }
        public string Version { get; set; }
    }

    /// <summary>§4.1</summary>
    internal sealed class CaptureApp
    {
        public string Name { get; set; }
        public string Version { get; set; }
        public string Platform { get; set; }
        public string RunMode { get; set; }
    }

    /// <summary>§4.2</summary>
    internal sealed class CaptureSession
    {
        public string Id { get; set; }
        public int Sequence { get; set; }
    }

    /// <summary>§4.3</summary>
    internal sealed class CaptureLocale
    {
        public string Code { get; set; }
        public string Source { get; set; }
    }

    /// <summary>§4.4</summary>
    internal sealed class CaptureScreen
    {
        public int Width { get; set; }
        public int Height { get; set; }
        public double? Dpi { get; set; }                 // required, may be null
        public CaptureRect SafeArea { get; set; }        // optional
    }

    /// <summary>§4.5</summary>
    internal sealed class CaptureScenes
    {
        public string Active { get; set; }
        public List<CaptureLoadedScene> Loaded { get; set; }
    }

    /// <summary>One entry of <c>scenes.loaded</c>.</summary>
    internal sealed class CaptureLoadedScene
    {
        public string Segment { get; set; }
        public string Name { get; set; }
        public string Path { get; set; }                 // required, may be null
    }

    /// <summary>§5</summary>
    internal sealed class CaptureNode
    {
        public string Id { get; set; }
        public string Path { get; set; }
        public string Component { get; set; }
        public string Text { get; set; }
        public CaptureKey Key { get; set; }              // required, may be null
        public CaptureRect Rect { get; set; }
        public List<CapturePoint> Corners { get; set; }  // optional
        public double PxPerUnit { get; set; }
        public string Overflow { get; set; }
        public CaptureStyle Style { get; set; }
        public CaptureCanvas Canvas { get; set; }        // optional
        public JsonValue Native { get; set; }            // optional, object
        public JsonValue Extensions { get; set; }        // optional, object
    }

    /// <summary>§5.2</summary>
    internal sealed class CaptureCanvas
    {
        public string Path { get; set; }
        public string RenderMode { get; set; }
        public string SortingLayer { get; set; }         // optional
        public int? SortingOrder { get; set; }           // optional
    }

    /// <summary>§7.2 rect.</summary>
    internal sealed class CaptureRect
    {
        public double X { get; set; }
        public double Y { get; set; }
        public double W { get; set; }
        public double H { get; set; }
    }

    /// <summary>§7.2 one corner, written as [x, y].</summary>
    internal sealed class CapturePoint
    {
        public double X { get; set; }
        public double Y { get; set; }

        public CapturePoint() { }

        public CapturePoint(double x, double y)
        {
            X = x;
            Y = y;
        }
    }

    /// <summary>§8.1</summary>
    internal sealed class CaptureKey
    {
        public string Source { get; set; }
        public string Table { get; set; }                // required, may be null
        public string TableId { get; set; }              // optional
        public string Entry { get; set; }
        public string EntryId { get; set; }              // optional
        public string Raw { get; set; }
    }

    /// <summary>§10</summary>
    internal sealed class CaptureStyle
    {
        public CaptureFont Font { get; set; }
        public double FontSize { get; set; }
        public CaptureAutoSize AutoSize { get; set; }    // required, may be null
        public List<string> FontStyle { get; set; }
        public CaptureAlign Align { get; set; }
        public bool Wrap { get; set; }
        public CaptureSpacing LineSpacing { get; set; }
        public CaptureSpacing CharacterSpacing { get; set; } // required, may be null
        public string Color { get; set; }
        public bool RichText { get; set; }
    }

    internal sealed class CaptureFont
    {
        public string Name { get; set; }
        public string AssetPath { get; set; }            // required, may be null
        public string Guid { get; set; }                 // required, may be null
    }

    internal sealed class CaptureAutoSize
    {
        public double Min { get; set; }
        public double Max { get; set; }
    }

    internal sealed class CaptureAlign
    {
        public string Horizontal { get; set; }
        public string Vertical { get; set; }
    }

    /// <summary><c>lineSpacing</c> and <c>characterSpacing</c>.</summary>
    internal sealed class CaptureSpacing
    {
        public double Value { get; set; }
        public string Unit { get; set; }
    }

    /// <summary>§12</summary>
    internal sealed class CaptureImages
    {
        public CaptureImage Full { get; set; }
        public CaptureImage NoText { get; set; }         // required, may be null
    }

    internal sealed class CaptureImage
    {
        public string File { get; set; }
        public int Width { get; set; }
        public int Height { get; set; }
    }
}
#endif
