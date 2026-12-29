using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using BepInEx.Logging;
using UnityEngine;
using UnityEngine.Rendering;

namespace CRC3D3_RenderDoc;

/// <summary>
/// Names parts of the frame for RenderDoc and other capture tools, also for other mods. Does nothing until <see cref="Available"/>.
/// </summary>
/// <remarks>
/// Without a reference to this assembly, in a plugin with
/// <c>[BepInDependency("fiolancs.crc3d3.renderdoc", BepInDependency.DependencyFlags.SoftDependency)]</c>:
/// <code>
/// if (!Chainloader.PluginInfos.TryGetValue("fiolancs.crc3d3.renderdoc", out var plugin))
///     return; // not installed
/// var api = plugin.Instance.GetType().Assembly.GetType("CRC3D3_RenderDoc.RenderDoc");
/// var begin = AccessTools.MethodDelegate&lt;Action&lt;CommandBuffer, string&gt;&gt;(AccessTools.Method(api, "Begin"));
/// </code>
/// </remarks>
public static class RenderDoc
{
    /// <summary>Raised when a member changes or goes away.</summary>
    public static readonly int Version = 1;

    private static readonly Dictionary<string, IntPtr> names = [];

    /// <summary>True once this plugin has loaded, unless the settings turn the events off.</summary>
    public static bool Available { get; private set; }

    /// <summary>
    /// Names the commands from here to the next <see cref="End"/>. Main thread only. Each name is kept for good, so do not
    /// put changing values in it.
    /// </summary>
    public static void Begin(CommandBuffer commands, string name)
    {
        if (!Available)
            return;
        // Never freed: recorded commands point at it.
        if (!names.TryGetValue(name, out IntPtr text))
            names[name] = text = Marshal.StringToHGlobalUni(name);
        // Not IssuePluginEvent, here and in End: Unity resets its state around that, and reflections lose their flipped triangles.
        commands.IssuePluginEventAndData(Annotations.RenderEvent, 0, text);
    }

    public static void End(CommandBuffer commands)
    {
        if (Available)
            commands.IssuePluginEventAndData(Annotations.RenderEvent, 0, IntPtr.Zero);
    }

    internal static void Start(ManualLogSource log, bool onlyWithTool)
    {
        IntPtr texture = Texture2D.blackTexture.GetNativeTexturePtr();
        if (texture == IntPtr.Zero)
        {
            log.LogError("Direct3D is not ready, no events are added.");
            return;
        }
        Annotations.Open(texture);
        Available = !onlyWithTool || Annotations.HasTool;
        if (!Available)
            log.LogInfo("No capture tool detected, no events are added.");
    }
}
