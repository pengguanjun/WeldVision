using System.Runtime.InteropServices;

namespace WeldVision.Infrastructure.Native;

internal static partial class NativeMethods
{
    [LibraryImport("WeldVision.Algorithms.Native", EntryPoint = "WeldVision_RunSeamDetection", StringMarshalling = StringMarshalling.Utf16)]
    internal static partial IntPtr RunSeamDetection(string pointCloudPath, string gunModelPath, string referenceImagePath);

    [LibraryImport("WeldVision.Algorithms.Native", EntryPoint = "WeldVision_FreeString")]
    internal static partial void FreeString(IntPtr value);
}
