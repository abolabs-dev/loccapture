#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;

namespace LocCapture.Core
{
    /// <summary>Base type for errors raised by LocCapture.</summary>
    internal class LocCaptureException : Exception
    {
        public LocCaptureException(string message) : base(message) { }
        public LocCaptureException(string message, Exception inner) : base(message, inner) { }
    }

    /// <summary>The key adapter configuration file is invalid or cannot be applied.</summary>
    internal sealed class LocCaptureConfigException : LocCaptureException
    {
        public LocCaptureConfigException(string message) : base(message) { }
        public LocCaptureConfigException(string message, Exception inner) : base(message, inner) { }
    }

    /// <summary>Two nodes of one capture have the same id (spec §11.2).</summary>
    internal sealed class LocCaptureDuplicateIdException : LocCaptureException
    {
        public string Id { get; }
        public string FirstPath { get; }
        public string SecondPath { get; }

        public LocCaptureDuplicateIdException(string id, string firstPath, string secondPath)
            : base("Duplicate node id '" + id + "': path '" + firstPath + "' and path '" + secondPath + "'. The capture is not written.")
        {
            Id = id;
            FirstPath = firstPath;
            SecondPath = secondPath;
        }
    }

    /// <summary>An argument (for example a TextMeshPro enum name) is not recognized.</summary>
    internal sealed class LocCaptureArgumentException : ArgumentException
    {
        public LocCaptureArgumentException(string message, string paramName) : base(message, paramName) { }
    }
}
#endif
