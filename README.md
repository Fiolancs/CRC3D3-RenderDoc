# CRC3D3-RenderDoc

A BepInEx 5 patcher and plugin for profiling CRC 3D 3 with [RenderDoc](https://renderdoc.org).

- **Patcher**: loads RenderDoc into the game at startup, so that you can attach to the running game from RenderDoc. It can also open the RenderDoc UI for you. Use this instead of launching the game from the RenderDoc UI, which may cause BepInEx to not load.
- **Plugin**: adds user defined annotation events to cameras and passes, so that captures are easier to read. It also provides an API for other mods to add their own, or they can call the DirectX functions directly. It does not depend on RenderDoc, so in theory any Direct3D 11 profiling tool that shows these events works.

The two are independent: install both or only the one you need, and remove either at any time.

RenderDoc is not included.

## Building

Requires the game and the .NET SDK.

```
dotnet build -c Release
```

## Installing

Requires BepInEx 5. The patcher also requires RenderDoc.

1. Copy `CRC3D3_RenderDocPatcher.dll` into `BepInEx/patchers`.
1. Copy `CRC3D3_RenderDocPlugin.dll` into `BepInEx/plugins`.
1. Start the game once, so that `BepInEx/config/fiolancs.crc3d3.renderdoc.cfg` is created.
1. Set `EnablePatcher` to `true`. If RenderDoc is not in `C:\Program Files\RenderDoc`, also set `DllPath`.
1. Restart the game.

## For other mods

Mods can add their own names through `CRC3D3_RenderDoc.RenderDoc`, see [RenderDoc.cs](plugin/RenderDoc.cs).

## Honesty Disclosure

This plugin was made with Claude Code, an AI coding tool.
