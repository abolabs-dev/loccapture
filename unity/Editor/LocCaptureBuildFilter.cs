using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build;

namespace LocCapture.Build
{
    /// <summary>
    /// Removes the LocCapture runtime assemblies from builds that are not Development Builds.
    /// Their code is already inside <c>#if UNITY_EDITOR || DEVELOPMENT_BUILD</c>; this step also keeps
    /// the (empty) assemblies themselves out of release builds. Development Builds are not changed.
    /// </summary>
    internal sealed class LocCaptureBuildFilter : IFilterBuildAssemblies
    {
        internal static readonly string[] RuntimeAssemblyNames =
        {
            "LocCapture.Runtime",
            "LocCapture.Runtime.Tmp",
            "LocCapture.Runtime.Localization",
            "LocCapture.Runtime.InputSystem",
        };

        public int callbackOrder => 0;

        public string[] OnFilterAssemblies(BuildOptions buildOptions, string[] assemblies)
        {
            if ((buildOptions & BuildOptions.Development) != 0) return assemblies;
            if (assemblies == null) return null;
            var kept = new List<string>(assemblies.Length);
            foreach (string assembly in assemblies)
            {
                if (!IsRuntimeAssembly(assembly)) kept.Add(assembly);
            }
            return kept.ToArray();
        }

        internal static bool IsRuntimeAssembly(string assembly)
        {
            if (string.IsNullOrEmpty(assembly)) return false;
            string name = assembly.Replace('\\', '/');
            int slash = name.LastIndexOf('/');
            if (slash >= 0) name = name.Substring(slash + 1);
            if (name.EndsWith(".dll", StringComparison.OrdinalIgnoreCase)) name = name.Substring(0, name.Length - 4);
            return Array.IndexOf(RuntimeAssemblyNames, name) >= 0;
        }
    }
}
