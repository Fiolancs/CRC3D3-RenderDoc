using BepInEx.Configuration;

namespace CRC3D3_RenderDoc;

internal enum PluginMode { Off, ApiOnly, Detect, Always }

internal enum OpenMode { Never, OnStart }

/// <summary>
/// Also compiled into the patcher. Both write the same file, and each would drop the descriptions of settings it does not know.
/// </summary>
internal sealed class Settings(ConfigFile file)
{
    private const string Section = "RenderDoc";

    public readonly bool EnablePatcher = file.Bind(Section, nameof(EnablePatcher), false,
        "Load RenderDoc into the game. Restart required.").Value;

    public readonly string DllPath = file.Bind(Section, nameof(DllPath), @"C:\Program Files\RenderDoc\renderdoc.dll",
        "Full path to renderdoc.dll. Restart required.").Value;

    public readonly OpenMode OpenRenderDoc = file.Bind(Section, nameof(OpenRenderDoc), OpenMode.Never,
        "OnStart: The patcher also opens RenderDoc, connected to the game. Restart required.").Value;

    public readonly PluginMode PluginMode = file.Bind(Section, nameof(PluginMode), PluginMode.Detect,
        "Plugin operation mode. Restart required.\n" +
        "Off: None.\n" +
        "ApiOnly: Expose API only. See CRC3D3_RenderDoc.RenderDoc\n" +
        "Detect: Checks at startup if a profiling tool is attached. Turns plugin off if nothing is detected.\n" +
        "Always: Emit events without checking.").Value;
}
