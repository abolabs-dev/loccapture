#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Runtime.CompilerServices;
using UnityEngine.Scripting;

[assembly: AlwaysLinkAssembly]
[assembly: InternalsVisibleTo("LocCapture.Tests.Editor.Localization")]
#endif
