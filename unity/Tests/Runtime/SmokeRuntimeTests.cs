using System.Collections;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace LocCapture.Tests
{
    public class SmokeRuntimeTests
    {
        [UnityTest]
        public IEnumerator SpecVersionIs01AfterOneFrame()
        {
            yield return null;
            Assert.AreEqual("0.1", LocCaptureInfo.SpecVersion);
        }
    }
}
