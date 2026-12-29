using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;

namespace CRC3D3_RenderDoc;

public static class RenderDocPatcher
{
    private const string ConfigFileName = "fiolancs.crc3d3.renderdoc.cfg";

    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern IntPtr LoadLibraryW(string lpFileName);

    // Required by BepInEx preloader
    public static IEnumerable<string> TargetDLLs { get; } = Array.Empty<string>();

    // Runs before Unity creates its graphics device
    public static void Initialize()
    {
        // The file is created with the default values on first run
        Settings settings = new(new ConfigFile(Path.Combine(Paths.ConfigPath, ConfigFileName), true));
        if (!settings.EnablePatcher)
            return;

        ManualLogSource log = Logger.CreateLogSource("RenderDocPatcher");
        string path = settings.DllPath;
        IntPtr library = LoadLibraryW(path);
        if (library == IntPtr.Zero)
        {
            log.LogError($"Could not load '{path}' (Win32 error {Marshal.GetLastWin32Error()})");
            return;
        }
        log.LogInfo($"Loaded '{path}'");
        if (settings.OpenRenderDoc == OpenMode.OnStart && !ReplayWindow.Open(library))
            log.LogError("Could not open RenderDoc.");
    }

    public static void Patch(Mono.Cecil.AssemblyDefinition assembly) { }
}
