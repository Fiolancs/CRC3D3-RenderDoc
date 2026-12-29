using System;
using BepInEx;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Rendering;

namespace CRC3D3_RenderDoc;

[BepInPlugin("fiolancs.crc3d3.renderdoc", MyPluginInfo.PLUGIN_NAME, MyPluginInfo.PLUGIN_VERSION)]
public class Plugin : BaseUnityPlugin
{
    private void Awake()
    {
        PluginMode mode = new Settings(Config).PluginMode;
        if (mode == PluginMode.Off)
            return;
        if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Direct3D11)
        {
            Logger.LogError($"Direct3D 11 supported only, {SystemInfo.graphicsDeviceType} detected");
            return;
        }
        RenderDoc.Start(Logger, mode == PluginMode.Detect);
        if (RenderDoc.Available && mode != PluginMode.ApiOnly)
            NameCamerasAndPasses();
    }

    private void NameCamerasAndPasses()
    {
        Harmony harmony = new(Info.Metadata.GUID);
        try
        {
            CameraNames.Install(harmony);
        }
        catch (Exception exception)
        {
            harmony.UnpatchSelf();
            Logger.LogError($"Error trying to insert events: {exception}");
            return;
        }
        ComputePassNames.Start();
    }
}
