#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Runtime.CompilerServices;
using UnityEngine.Scripting;

[assembly: AlwaysLinkAssembly]
[assembly: InternalsVisibleTo("LocCapture.Runtime.Tmp")]
[assembly: InternalsVisibleTo("LocCapture.Runtime.Localization")]
[assembly: InternalsVisibleTo("LocCapture.Runtime.InputSystem")]
[assembly: InternalsVisibleTo("LocCapture.Tests.Editor")]
[assembly: InternalsVisibleTo("LocCapture.Tests.Runtime")]
#endif
