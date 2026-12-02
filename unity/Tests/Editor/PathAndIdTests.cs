using System.Collections.Generic;
using System.Text.RegularExpressions;
using LocCapture.Core;
using NUnit.Framework;

namespace LocCapture.Tests
{
    public class PathAndIdTests
    {
        private const string MenuPathLiteral = "Menu[0]/Canvas[0]/UI\\/Main[0]/Slot\\[2\\][1]/Label[0]";

        [TestCase("UI/Main", "UI\\/Main")]
        [TestCase("Slot[2]", "Slot\\[2\\]")]
        [TestCase("C:\\tmp", "C:\\\\tmp")]
        [TestCase("a\\/b", "a\\\\\\/b")]
        [TestCase("商店", "商店")]
        public void Escape_SpecialCharacters(string name, string expected)
        {
            Assert.AreEqual(expected, CapturePath.Escape(name));
        }

        [TestCase(0, 0)]
        [TestCase(2, 1)]
        [TestCase(3, 0)]
        public void SameNameIndex_CountsExactSameNamesBefore(int position, int expectedIndex)
        {
            var names = new List<string> { "Item(Clone)", "Header", "Item(Clone)", "item(clone)" };
            Assert.AreEqual(expectedIndex, CapturePath.SameNameIndex(names, position));
        }

        [Test]
        public void SceneSegment_SameNamedScenes()
        {
            var scenes = new List<string> { "Shop", "Menu", "Shop" };
            Assert.AreEqual("Shop[1]", CapturePath.Segment(scenes, 2));
            Assert.AreEqual("Menu[0]", CapturePath.Segment(scenes, 1));
        }

        private static IEnumerable<TestCaseData> IdVectors()
        {
            yield return new TestCaseData("Shop[0]/Canvas[0]/Header[0]/Title[0]", "e725ceaa2bcb6ff7");
            yield return new TestCaseData("Shop[0]/Canvas[0]/Header[0]/Coins[0]", "74dbf4572cf64081");
            yield return new TestCaseData("Shop[0]/Canvas[0]/ItemList[0]/Item(Clone)[0]/Description[0]", "2ed249a9cd75b700");
            yield return new TestCaseData("Shop[0]/Canvas[0]/ItemList[0]/Item(Clone)[0]/BuyButton[0]/Label[0]", "73fb7ce099a868dd");
            yield return new TestCaseData("Shop[0]/Canvas[0]/ItemList[0]/Item(Clone)[1]/BuyButton[0]/Label[0]", "7bbb4ccfe64d5a34");
            yield return new TestCaseData("Shop[0]/Canvas[0]/Banner[0]/Text[0]", "aa3105f297efa22d");
            yield return new TestCaseData("Shop[0]/Canvas[0]/Footer[0]/Hint[0]", "95a34c6b8a62e6b0");
            yield return new TestCaseData(BuildMenuPath(), "1e0ac918ae5fe562").SetName("{m}(Menu path built from names)");
            yield return new TestCaseData("商店[0]/画布[0]/标题[0]", "61e854a3721762f8");
            yield return new TestCaseData("DontDestroyOnLoad[0]/Overlay[0]/Toast[0]", "f959ebd317496824");
            yield return new TestCaseData("Shop[1]/Canvas[0]/Header[0]/Title[0]", "e78f061798c92146");
        }

        // Built with the same functions the producer uses: names Menu, Canvas, UI/Main, Slot[2] (index 1), Label.
        private static string BuildMenuPath()
        {
            var slotSiblings = new List<string> { "Slot[2]", "Slot[2]" };
            return CapturePath.Join(new[]
            {
                CapturePath.Segment(new List<string> { "Menu" }, 0),
                CapturePath.Segment("Canvas", 0),
                CapturePath.Segment("UI/Main", 0),
                CapturePath.Segment(slotSiblings, 1),
                CapturePath.Segment("Label", 0),
            });
        }

        [TestCaseSource(nameof(IdVectors))]
        public void NodeId_MatchesSpecAndSampleVectors(string path, string expectedId)
        {
            if (path.StartsWith("Menu[", System.StringComparison.Ordinal))
                Assert.AreEqual(MenuPathLiteral, path);
            Assert.AreEqual(expectedId, CapturePath.ComputeId(path));
        }

        [TestCaseSource(nameof(IdVectors))]
        public void NodeId_IsLowercase16Hex(string path, string expectedId)
        {
            var pattern = new Regex("^[0-9a-f]{16}$");
            Assert.IsTrue(pattern.IsMatch(CapturePath.ComputeId(path)), "computed id for " + path);
            Assert.IsTrue(pattern.IsMatch(expectedId), "expected id for " + path);
        }

        [Test]
        public void DuplicateId_Throws()
        {
            const string path = "Shop[0]/Canvas[0]/Header[0]/Title[0]";
            var nodes = new List<KeyValuePair<string, string>>
            {
                new KeyValuePair<string, string>(CapturePath.ComputeId(path), path),
                new KeyValuePair<string, string>(CapturePath.ComputeId("Shop[0]/Canvas[0]/Header[0]/Coins[0]"), "Shop[0]/Canvas[0]/Header[0]/Coins[0]"),
                new KeyValuePair<string, string>(CapturePath.ComputeId(path), path),
            };
            var ex = Assert.Throws<LocCaptureDuplicateIdException>(() => CapturePath.EnsureUniqueIds(nodes));
            StringAssert.Contains(path, ex.Message);
            Assert.AreEqual(path, ex.FirstPath);
            Assert.AreEqual(path, ex.SecondPath);
        }
    }
}
