using System;
using System.Reflection;
using LocCapture.Build;
using NUnit.Framework;
using UnityEditor;
using UnityEngine.Scripting;

namespace LocCapture.Tests
{
    public class BuildFilterTests
    {
        private static readonly string[] Assemblies =
        {
            "Library/Bee/PlayerScriptAssemblies/LocCapture.Runtime.dll",
            "LocCapture.Runtime.Tmp.dll",
            "E:\\Game\\Library\\Bee\\PlayerScriptAssemblies\\LocCapture.Runtime.Localization.dll",
            "LocCapture.Runtime.InputSystem",
            "LocCapture.Samples.Demo.dll",
            "LocCapture.Tests.Runtime.dll",
            "UnityEngine.UI.dll",
        };

        [Test]
        public void ReleaseBuildRemovesOnlyTheRuntimeAssemblies()
        {
            string[] result = new LocCaptureBuildFilter().OnFilterAssemblies(BuildOptions.None, Assemblies);
            CollectionAssert.AreEqual(new[] { "LocCapture.Samples.Demo.dll", "LocCapture.Tests.Runtime.dll", "UnityEngine.UI.dll" }, result);
        }

        [Test]
        public void DevelopmentBuildKeepsAllAssemblies()
        {
            string[] result = new LocCaptureBuildFilter().OnFilterAssemblies(BuildOptions.Development, Assemblies);
            CollectionAssert.AreEqual(Assemblies, result);
        }

        [Test]
        public void LoadedRuntimeAssembliesAreAlwaysLinked()
        {
            Assert.IsTrue(Attribute.IsDefined(typeof(LocCaptureInfo).Assembly, typeof(AlwaysLinkAssemblyAttribute)), "LocCapture.Runtime");
            foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                string name = assembly.GetName().Name;
                if (Array.IndexOf(LocCaptureBuildFilter.RuntimeAssemblyNames, name) < 0) continue;
                Assert.IsTrue(Attribute.IsDefined(assembly, typeof(AlwaysLinkAssemblyAttribute)), name);
            }
        }
    }
}
