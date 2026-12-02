using NUnit.Framework;

namespace LocCapture.Tests
{
    public class SmokeEditorTests
    {
        [Test]
        public void SpecVersionIs01()
        {
            Assert.AreEqual("0.1", LocCaptureInfo.SpecVersion);
        }
    }
}
