using System;
using System.Runtime.InteropServices;

/// <summary>RenderDoc's own window, opened through the interface that renderdoc.dll offers to the program it is loaded into.</summary>
internal static unsafe class ReplayWindow
{
    // From renderdoc_app.h, which is installed with RenderDoc: the first version, and places in RENDERDOC_API_1_0_0.
    private const int ApiVersion = 10000, IsTargetControlConnected = 16, LaunchReplayUI = 17;

    [DllImport("kernel32", CharSet = CharSet.Ansi, ExactSpelling = true)]
    private static extern IntPtr GetProcAddress(IntPtr library, string name);

    /// <summary>Opens the window connected to the game, unless one already is. False if RenderDoc could not open it.</summary>
    public static bool Open(IntPtr library)
    {
        IntPtr getApi = GetProcAddress(library, "RENDERDOC_GetAPI");
        if (getApi == IntPtr.Zero)
            return false; // DllPath is some other DLL
        IntPtr* api;
        if (((delegate* unmanaged[Cdecl]<int, IntPtr**, int>)getApi)(ApiVersion, &api) == 0)
            return false;
        if (((delegate* unmanaged[Cdecl]<uint>)api[IsTargetControlConnected])() != 0)
            return true;
        return ((delegate* unmanaged[Cdecl]<uint, IntPtr, uint>)api[LaunchReplayUI])(1, IntPtr.Zero) != 0;
    }
}
