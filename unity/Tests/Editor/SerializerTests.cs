using System;
using System.IO;
using System.Text;
using LocCapture.Core;
using NUnit.Framework;

namespace LocCapture.Tests
{
    public class SerializerTests
    {
        private const string GoldenPath = "Packages/com.abolabs.loccapture/Tests/Editor/Data/capture-golden-v0.1.json";

        [Test]
        public void Golden_SampleCapture_ByteExact()
        {
            byte[] expected = File.ReadAllBytes(Path.GetFullPath(GoldenPath));
            byte[] actual = CaptureJsonWriter.Serialize(SampleCaptureFactory.BuildSpecSample());

            int length = Math.Min(expected.Length, actual.Length);
            for (int i = 0; i < length; i++)
            {
                if (expected[i] != actual[i])
                    Assert.Fail("First difference at byte " + i + ".\nExpected near: " + Around(expected, i) + "\nActual near:   " + Around(actual, i));
            }
            Assert.AreEqual(expected.Length, actual.Length, "Byte length differs; the shorter one is a prefix of the longer one.");
        }

        private static string Around(byte[] bytes, int index)
        {
            int start = Math.Max(0, index - 40);
            int count = Math.Min(bytes.Length - start, 80);
            return Encoding.UTF8.GetString(bytes, start, count).Replace("\n", "\\n");
        }

        [Test]
        public void String_Escaping()
        {
            string input = "a\"b\\c\nd\te\u0001f/g\u007f商";
            string expected = "\"a\\\"b\\\\c\\nd\\te\\u0001f/g\u007f商\"";
            string quoted = CaptureJsonWriter.QuoteString(input);
            Assert.AreEqual(expected, quoted);
            CollectionAssert.AreEqual(new UTF8Encoding(false).GetBytes(expected), new UTF8Encoding(false).GetBytes(quoted));

            // The other named escapes and the \u00xx form in lower-case hex.
            Assert.AreEqual("\"\\b\\f\\r\\u001f\\u0000\"", CaptureJsonWriter.QuoteString("\b\f\r\u001f\u0000"));
        }

        [Test]
        public void Number_Formatting()
        {
            // coordinates (2 decimals)
            Assert.AreEqual("1013.33", CaptureJsonWriter.FormatCoordinate(1013.333333));
            Assert.AreEqual("1546.67", CaptureJsonWriter.FormatCoordinate(1546.666666));
            Assert.AreEqual("160", CaptureJsonWriter.FormatCoordinate(160.0));
            Assert.AreEqual("-12.35", CaptureJsonWriter.FormatCoordinate(-12.346));
            Assert.AreEqual("0", CaptureJsonWriter.FormatCoordinate(-0.001));
            Assert.AreEqual("0.5", CaptureJsonWriter.FormatCoordinate(0.5));

            // other fractional fields (4 decimals)
            Assert.AreEqual("1.3333", CaptureJsonWriter.FormatDecimal(1.333333));
            Assert.AreEqual("48", CaptureJsonWriter.FormatDecimal(48.0));
            Assert.AreEqual("0.1235", CaptureJsonWriter.FormatDecimal(0.12346));
            Assert.AreEqual("4", CaptureJsonWriter.FormatDecimal(4.00004));
            Assert.AreEqual("0", CaptureJsonWriter.FormatDecimal(-0.00001));

            // integers
            Assert.AreEqual("2560", CaptureJsonWriter.FormatInteger(2560));
            Assert.AreEqual("-3", CaptureJsonWriter.FormatInteger(-3));

            // native values: written with their own precision, not rounded
            Assert.AreEqual("0.1", CaptureJsonWriter.FormatValue(JsonValue.FromFloat(0.1f)));
            Assert.AreEqual("4.00004", CaptureJsonWriter.FormatValue(JsonValue.FromFloat(4.00004f)));
            Assert.AreEqual("1.333333", CaptureJsonWriter.FormatValue(JsonValue.FromDouble(1.333333)));
            Assert.AreEqual("1.23456789", CaptureJsonWriter.FormatValue(JsonValue.FromDouble(1.23456789)));
            Assert.AreEqual("12345678901", CaptureJsonWriter.FormatValue(JsonValue.FromLong(12345678901L)));

            // The same rules apply inside a serialized capture.
            CaptureDocument doc = SampleCaptureFactory.BuildMinimal();
            CaptureNode node = doc.Nodes[0];
            node.Rect.X = 1013.333333;
            node.Rect.Y = -0.001;
            node.PxPerUnit = 1.333333;
            node.Style.FontSize = 48.0;
            doc.Screen.Width = 2560;
            node.Native = JsonValue.NewObject()
                .Add("f", 4.00004f)
                .Add("d", 1.333333)
                .Add("l", 12345678901L);
            string json = CaptureJsonWriter.SerializeToString(doc);
            StringAssert.Contains("\"x\": 1013.33,", json);
            StringAssert.Contains("\"y\": 0,", json);
            StringAssert.Contains("\"pxPerUnit\": 1.3333,", json);
            StringAssert.Contains("\"fontSize\": 48,", json);
            StringAssert.Contains("\"width\": 2560,", json);
            StringAssert.Contains("\"f\": 4.00004,", json);
            StringAssert.Contains("\"d\": 1.333333,", json);
            StringAssert.Contains("\"l\": 12345678901\n", json);
        }

        [TestCase("rect.x", double.NaN)]
        [TestCase("rect.x", double.PositiveInfinity)]
        [TestCase("rect.x", double.NegativeInfinity)]
        [TestCase("pxPerUnit", double.NaN)]
        [TestCase("pxPerUnit", double.PositiveInfinity)]
        [TestCase("pxPerUnit", double.NegativeInfinity)]
        [TestCase("native.double", double.NaN)]
        [TestCase("native.double", double.PositiveInfinity)]
        [TestCase("native.double", double.NegativeInfinity)]
        [TestCase("native.float", double.NaN)]
        [TestCase("native.float", double.PositiveInfinity)]
        [TestCase("native.float", double.NegativeInfinity)]
        public void NonFiniteNumber_Throws(string location, double value)
        {
            CaptureDocument doc = SampleCaptureFactory.BuildMinimal();
            CaptureNode node = doc.Nodes[0];
            switch (location)
            {
                case "rect.x": node.Rect.X = value; break;
                case "pxPerUnit": node.PxPerUnit = value; break;
                case "native.double": node.Native = JsonValue.NewObject().Add("v", value); break;
                case "native.float": node.Native = JsonValue.NewObject().Add("v", (float)value); break;
                default: Assert.Fail("unknown location " + location); break;
            }
            byte[] output = null;
            Assert.That(() => output = CaptureJsonWriter.Serialize(doc), Throws.InstanceOf<LocCaptureException>());
            Assert.IsNull(output);
        }

        [Test]
        public void NoTextSizeMismatch_Throws()
        {
            CaptureDocument widthDiffers = SampleCaptureFactory.BuildMinimal();
            widthDiffers.Images.NoText.Width = 1919;
            Assert.That(() => CaptureJsonWriter.Serialize(widthDiffers), Throws.InstanceOf<LocCaptureException>());

            CaptureDocument heightDiffers = SampleCaptureFactory.BuildMinimal();
            heightDiffers.Images.NoText.Height = 1081;
            Assert.That(() => CaptureJsonWriter.Serialize(heightDiffers), Throws.InstanceOf<LocCaptureException>());

            CaptureDocument noText = SampleCaptureFactory.BuildMinimal();
            noText.Images.NoText = null;
            string json = CaptureJsonWriter.SerializeToString(noText);
            StringAssert.Contains("\"noText\": null\n", json);
        }

        [Test]
        public void CapturedAt_UtcOnly_WholeSeconds()
        {
            CaptureDocument doc = SampleCaptureFactory.BuildMinimal();
            doc.CapturedAt = new DateTime(2026, 12, 1, 7, 30, 12, 345, DateTimeKind.Utc);
            StringAssert.Contains("\"capturedAt\": \"2026-12-01T07:30:12Z\",", CaptureJsonWriter.SerializeToString(doc));
            Assert.AreEqual("2026-12-01T07:30:12Z", CaptureJsonWriter.FormatCapturedAt(doc.CapturedAt));

            doc.CapturedAt = new DateTime(2026, 12, 1, 7, 30, 12, 345, DateTimeKind.Local);
            Assert.That(() => CaptureJsonWriter.Serialize(doc), Throws.InstanceOf<LocCaptureException>());

            doc.CapturedAt = new DateTime(2026, 12, 1, 7, 30, 12, 345, DateTimeKind.Unspecified);
            Assert.That(() => CaptureJsonWriter.Serialize(doc), Throws.InstanceOf<LocCaptureException>());
        }

        [Test]
        public void OptionalNull_Omitted_RequiredNull_Written()
        {
            CaptureDocument doc = SampleCaptureFactory.BuildMinimal();
            CaptureNode node = doc.Nodes[0];
            node.Corners = null;
            node.Canvas = null;
            node.Native = null;
            node.Key = null;
            doc.Locale = null;

            string json = CaptureJsonWriter.SerializeToString(doc);
            StringAssert.DoesNotContain("\"corners\"", json);
            StringAssert.DoesNotContain("\"canvas\"", json);
            StringAssert.DoesNotContain("\"native\"", json);
            StringAssert.Contains("\"key\": null,", json);
            StringAssert.Contains("\"locale\": null,", json);
        }

        [Test]
        public void DuplicateId_Throws_NoOutput()
        {
            CaptureDocument doc = SampleCaptureFactory.BuildMinimal();
            doc.Nodes.Add(SampleCaptureFactory.MinimalNode(doc.Nodes[0].Path));

            byte[] bytes = null;
            string text = null;
            Assert.That(() => bytes = CaptureJsonWriter.Serialize(doc), Throws.InstanceOf<LocCaptureDuplicateIdException>());
            Assert.That(() => text = CaptureJsonWriter.SerializeToString(doc), Throws.InstanceOf<LocCaptureDuplicateIdException>());
            Assert.IsNull(bytes);
            Assert.IsNull(text);
        }

        [Test]
        public void NativeDuplicateKey_Throws()
        {
            JsonValue native = JsonValue.NewObject().Add("overflowMode", "Overflow");
            Assert.That(() => native.Add("overflowMode", "Ellipsis"), Throws.InstanceOf<LocCaptureException>());
        }
    }
}
