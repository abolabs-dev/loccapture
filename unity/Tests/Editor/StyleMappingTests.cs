using System;
using System.Collections.Generic;
using LocCapture.Core;
using NUnit.Framework;
using UnityEngine;

namespace LocCapture.Tests
{
    public class StyleMappingTests
    {
        [TestCase(true, VerticalWrapMode.Truncate, "shrink")]
        [TestCase(true, VerticalWrapMode.Overflow, "shrink")]
        [TestCase(false, VerticalWrapMode.Truncate, "clip")]
        [TestCase(false, VerticalWrapMode.Overflow, "visible")]
        public void Overflow_LegacyText_TableA1(bool bestFit, VerticalWrapMode verticalOverflow, string expected)
        {
            Assert.AreEqual(expected, StyleMapping.OverflowLegacy(bestFit, verticalOverflow, HorizontalWrapMode.Wrap));
            Assert.AreEqual(expected, StyleMapping.OverflowLegacy(bestFit, verticalOverflow, HorizontalWrapMode.Overflow));
        }

        [TestCase(true, "Truncate", "shrink")]
        [TestCase(false, "Overflow", "visible")]
        [TestCase(false, "Ellipsis", "ellipsis")]
        [TestCase(false, "Masking", "clip")]
        [TestCase(false, "Truncate", "clip")]
        [TestCase(false, "ScrollRect", "visible")]
        [TestCase(false, "Page", "clip")]
        [TestCase(false, "Linked", "clip")]
        public void Overflow_Tmp_TableA2(bool autoSizing, string overflowMode, string expected)
        {
            Assert.AreEqual(expected, StyleMapping.OverflowTmp(autoSizing, overflowMode));
        }

        [TestCase(TextAnchor.UpperLeft, "left", "top")]
        [TestCase(TextAnchor.UpperCenter, "center", "top")]
        [TestCase(TextAnchor.UpperRight, "right", "top")]
        [TestCase(TextAnchor.MiddleLeft, "left", "middle")]
        [TestCase(TextAnchor.MiddleCenter, "center", "middle")]
        [TestCase(TextAnchor.MiddleRight, "right", "middle")]
        [TestCase(TextAnchor.LowerLeft, "left", "bottom")]
        [TestCase(TextAnchor.LowerCenter, "center", "bottom")]
        [TestCase(TextAnchor.LowerRight, "right", "bottom")]
        public void Align_LegacyTextAnchor_AllNine(TextAnchor anchor, string horizontal, string vertical)
        {
            var align = StyleMapping.AlignLegacy(anchor);
            Assert.AreEqual(horizontal, align.Horizontal);
            Assert.AreEqual(vertical, align.Vertical);
        }

        [Test]
        public void Align_Tmp_HorizontalAndVertical()
        {
            Assert.AreEqual("left", StyleMapping.AlignHorizontalTmp("Left"));
            Assert.AreEqual("center", StyleMapping.AlignHorizontalTmp("Center"));
            Assert.AreEqual("right", StyleMapping.AlignHorizontalTmp("Right"));
            Assert.AreEqual("justified", StyleMapping.AlignHorizontalTmp("Justified"));
            Assert.AreEqual("flush", StyleMapping.AlignHorizontalTmp("Flush"));
            Assert.AreEqual("geometry", StyleMapping.AlignHorizontalTmp("Geometry"));

            Assert.AreEqual("top", StyleMapping.AlignVerticalTmp("Top"));
            Assert.AreEqual("middle", StyleMapping.AlignVerticalTmp("Middle"));
            Assert.AreEqual("bottom", StyleMapping.AlignVerticalTmp("Bottom"));
            Assert.AreEqual("baseline", StyleMapping.AlignVerticalTmp("Baseline"));
            Assert.AreEqual("midline", StyleMapping.AlignVerticalTmp("Geometry"));
            Assert.AreEqual("capline", StyleMapping.AlignVerticalTmp("Capline"));

            var combined = StyleMapping.AlignTmp("Justified", "Geometry");
            Assert.AreEqual("justified", combined.Horizontal);
            Assert.AreEqual("midline", combined.Vertical);
        }

        [Test]
        public void UnknownTmpName_Throws()
        {
            Assert.That(() => StyleMapping.OverflowTmp(false, "Foo"), Throws.InstanceOf<ArgumentException>());
            Assert.That(() => StyleMapping.AlignHorizontalTmp("Foo"), Throws.InstanceOf<ArgumentException>());
            Assert.That(() => StyleMapping.AlignVerticalTmp("Foo"), Throws.InstanceOf<ArgumentException>());
            Assert.That(() => StyleMapping.WrapTmp("Foo"), Throws.InstanceOf<ArgumentException>());
        }

        [TestCase(FontStyle.Normal, new string[0])]
        [TestCase(FontStyle.Bold, new[] { "bold" })]
        [TestCase(FontStyle.Italic, new[] { "italic" })]
        [TestCase(FontStyle.BoldAndItalic, new[] { "bold", "italic" })]
        public void FontStyle_Legacy(FontStyle style, string[] expected)
        {
            CollectionAssert.AreEqual(expected, StyleMapping.FontStyleLegacy(style));
        }

        [Test]
        public void FontStyle_Tmp_FixedOrderAndIgnoredFlags()
        {
            var flags = new List<string> { "SmallCaps", "Highlight", "Bold", "Underline", "Superscript", "Italic" };
            CollectionAssert.AreEqual(new[] { "bold", "italic", "underline", "smallCaps" }, StyleMapping.FontStyleTmp(flags));
            CollectionAssert.AreEqual(new string[0], StyleMapping.FontStyleTmp(new[] { "Normal" }));
        }

        [Test]
        public void Wrap_LegacyAndTmp()
        {
            Assert.IsTrue(StyleMapping.WrapLegacy(HorizontalWrapMode.Wrap));
            Assert.IsFalse(StyleMapping.WrapLegacy(HorizontalWrapMode.Overflow));

            Assert.IsTrue(StyleMapping.WrapTmp("Normal"));
            Assert.IsTrue(StyleMapping.WrapTmp("PreserveWhitespace"));
            Assert.IsFalse(StyleMapping.WrapTmp("NoWrap"));
            Assert.IsFalse(StyleMapping.WrapTmp("PreserveWhitespaceNoWrap"));

            Assert.IsTrue(StyleMapping.WrapTmp(true));
            Assert.IsFalse(StyleMapping.WrapTmp(false));
        }

        [TestCase(1f, 1f, 1f, 1f, "#FFFFFFFF")]
        [TestCase(1f, 0.835f, 0.31f, 1f, "#FFD54FFF")]
        [TestCase(0.5f, 0.5f, 0.5f, 0.5f, "#80808080")]
        [TestCase(1.2f, -0.1f, 0f, 1f, "#FF0000FF")]
        public void Color_ToHexRgba(float r, float g, float b, float a, string expected)
        {
            Assert.AreEqual(expected, StyleMapping.ColorToHexRgba(r, g, b, a));
            Assert.AreEqual(expected, StyleMapping.ColorToHexRgba(new Color(r, g, b, a)));
        }

        [Test]
        public void Spacing_LegacyAndTmp()
        {
            var legacyLine = StyleMapping.LineSpacingLegacy(1f);
            Assert.AreEqual(1.0, legacyLine.Value);
            Assert.AreEqual("multiplier", legacyLine.Unit);
            Assert.IsNull(StyleMapping.CharacterSpacingLegacy());

            var tmpLine = StyleMapping.LineSpacingTmp(4f);
            Assert.AreEqual(4.0, tmpLine.Value);
            Assert.AreEqual("em100", tmpLine.Unit);

            var tmpChar = StyleMapping.CharacterSpacingTmp(0f);
            Assert.AreEqual(0.0, tmpChar.Value);
            Assert.AreEqual("em100", tmpChar.Unit);
        }
    }
}
