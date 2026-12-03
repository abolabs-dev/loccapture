#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Generic;
using LocCapture.Core;
using UnityEngine;

namespace LocCapture.Capture
{
    /// <summary>Screen-space geometry of one node, measured before the image size is known.</summary>
    internal sealed class NodeGeometry
    {
        /// <summary>Unity screen points (origin bottom-left) of the world corners, in GetWorldCorners order.</summary>
        public Vector2[] ScreenCorners { get; } = new Vector2[4];

        /// <summary>Unity screen points of the local box center moved by +0.5 and -0.5 on the local vertical axis.</summary>
        public Vector2 UnitTop { get; set; }
        public Vector2 UnitBottom { get; set; }
    }

    /// <summary>Coordinates (spec §7, §10.1).</summary>
    internal static class ScreenMapping
    {
        private const double Tolerance = 0.01;

        /// <summary>The camera used to project a canvas (G-1). Throws for a World Space canvas without any camera.</summary>
        public static Camera CameraFor(Canvas rootCanvas, string nodePath)
        {
            switch (rootCanvas.renderMode)
            {
                case RenderMode.ScreenSpaceOverlay:
                    return null;
                case RenderMode.ScreenSpaceCamera:
                    return rootCanvas.worldCamera; // null: drawn like Overlay
                case RenderMode.WorldSpace:
                {
                    Camera camera = rootCanvas.worldCamera;
                    if (camera == null) camera = Camera.main;
                    if (camera == null)
                        throw new LocCaptureException(
                            "World Space canvas has no camera (Canvas.worldCamera is not set and there is no camera tagged MainCamera); node '" + nodePath + "'.");
                    return camera;
                }
                default:
                    throw new LocCaptureException("Unknown canvas render mode " + rootCanvas.renderMode + " for node '" + nodePath + "'.");
            }
        }

        public static string RenderModeName(RenderMode mode)
        {
            switch (mode)
            {
                case RenderMode.ScreenSpaceOverlay: return "screenSpaceOverlay";
                case RenderMode.ScreenSpaceCamera: return "screenSpaceCamera";
                case RenderMode.WorldSpace: return "worldSpace";
                default: throw new LocCaptureException("Unknown canvas render mode " + mode + ".");
            }
        }

        public static NodeGeometry Measure(RectTransform rectTransform, Camera camera)
        {
            var geometry = new NodeGeometry();
            var world = new Vector3[4];
            rectTransform.GetWorldCorners(world);
            for (int i = 0; i < 4; i++)
            {
                geometry.ScreenCorners[i] = RectTransformUtility.WorldToScreenPoint(camera, world[i]);
            }

            Vector2 center = rectTransform.rect.center;
            Vector3 top = rectTransform.TransformPoint(new Vector3(center.x, center.y + 0.5f, 0f));
            Vector3 bottom = rectTransform.TransformPoint(new Vector3(center.x, center.y - 0.5f, 0f));
            geometry.UnitTop = RectTransformUtility.WorldToScreenPoint(camera, top);
            geometry.UnitBottom = RectTransformUtility.WorldToScreenPoint(camera, bottom);
            return geometry;
        }

        /// <summary>Converts Unity screen points to image pixels (origin top-left).</summary>
        internal readonly struct ImageSpace
        {
            private readonly double _scaleX;
            private readonly double _scaleY;
            private readonly double _imageHeight;

            public ImageSpace(int screenWidth, int screenHeight, int imageWidth, int imageHeight)
            {
                if (screenWidth <= 0 || screenHeight <= 0)
                    throw new LocCaptureException("Screen size " + screenWidth + "x" + screenHeight + " is not usable.");
                _scaleX = imageWidth / (double)screenWidth;
                _scaleY = imageHeight / (double)screenHeight;
                _imageHeight = imageHeight;
            }

            public CapturePoint ToImage(Vector2 screenPoint)
            {
                return new CapturePoint(screenPoint.x * _scaleX, _imageHeight - screenPoint.y * _scaleY);
            }

            /// <summary>Converts a Unity screen rect (origin bottom-left) to an image rect (Y flipped).</summary>
            public CaptureRect ToImage(Rect screenRect)
            {
                return new CaptureRect
                {
                    X = screenRect.xMin * _scaleX,
                    Y = _imageHeight - screenRect.yMax * _scaleY,
                    W = screenRect.width * _scaleX,
                    H = screenRect.height * _scaleY,
                };
            }
        }

        /// <summary>Fills <c>rect</c>, <c>corners</c> and <c>pxPerUnit</c> of a node.</summary>
        public static void Apply(CaptureNode node, NodeGeometry geometry, ImageSpace space)
        {
            Vector2[] s = geometry.ScreenCorners;
            CapturePoint topLeft = space.ToImage(s[1]);
            CapturePoint topRight = space.ToImage(s[2]);
            CapturePoint bottomRight = space.ToImage(s[3]);
            CapturePoint bottomLeft = space.ToImage(s[0]);
            var corners = new List<CapturePoint> { topLeft, topRight, bottomRight, bottomLeft };

            double minX = double.MaxValue, minY = double.MaxValue, maxX = double.MinValue, maxY = double.MinValue;
            foreach (CapturePoint p in corners)
            {
                minX = Math.Min(minX, p.X);
                minY = Math.Min(minY, p.Y);
                maxX = Math.Max(maxX, p.X);
                maxY = Math.Max(maxY, p.Y);
            }
            node.Rect = new CaptureRect { X = minX, Y = minY, W = maxX - minX, H = maxY - minY };

            bool axisAligned =
                Near(topLeft.X, bottomLeft.X) &&
                Near(topRight.X, bottomRight.X) &&
                Near(topLeft.Y, topRight.Y) &&
                Near(bottomLeft.Y, bottomRight.Y) &&
                topLeft.X < topRight.X &&
                topLeft.Y < bottomLeft.Y;
            node.Corners = axisAligned ? null : corners;

            CapturePoint a = space.ToImage(geometry.UnitTop);
            CapturePoint b = space.ToImage(geometry.UnitBottom);
            double dx = a.X - b.X;
            double dy = a.Y - b.Y;
            node.PxPerUnit = Math.Sqrt(dx * dx + dy * dy);
        }

        private static bool Near(double a, double b)
        {
            return Math.Abs(a - b) <= Tolerance;
        }
    }
}
#endif
