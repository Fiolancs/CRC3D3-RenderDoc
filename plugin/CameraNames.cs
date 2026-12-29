using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using BepInEx;
using HarmonyLib;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.Rendering.Universal.Internal;

namespace CRC3D3_RenderDoc;

/// <summary>Names every camera and the passes inside it. The game was built without URP's own names.</summary>
internal static class CameraNames
{
    private static readonly Dictionary<(Type Pass, RenderPassEvent Event, string Camera), string> passNames = [];
    private static FieldInfo outlineQueue; // whether an outline pass is for opaque or transparent objects
    private static string cameraName;

    public static void Install(Harmony harmony)
    {
        outlineQueue = AccessTools.Field(AccessTools.Inner(typeof(OutlineRenderObjectsFeature), "OutlinePass"), "m_queueType")
            ?? throw new MissingFieldException("OutlinePass", "m_queueType");
        MethodInfo pass = AccessTools.DeclaredMethod(typeof(ScriptableRenderer), "ExecuteRenderPass")
            ?? throw new MissingMethodException(nameof(ScriptableRenderer), "ExecuteRenderPass");
        MethodInfo camera = AccessTools.DeclaredMethod(typeof(UniversalRenderPipeline), "RenderSingleCamera",
            [typeof(ScriptableRenderContext), typeof(CameraData).MakeByRefType()])
            ?? throw new MissingMethodException(nameof(UniversalRenderPipeline), "RenderSingleCamera");
        // Finalizers also run when the game's code throws.
        harmony.Patch(pass, prefix: new HarmonyMethod(typeof(CameraNames), nameof(BeforePass)),
            finalizer: new HarmonyMethod(typeof(CameraNames), nameof(AfterPass)));
        harmony.Patch(camera, prefix: new HarmonyMethod(typeof(CameraNames), nameof(BeforeCamera)),
            finalizer: new HarmonyMethod(typeof(CameraNames), nameof(AfterCamera)));
        // The end of the last camera would otherwise come in the next frame.
        RenderPipelineManager.endContextRendering += (context, _) => context.Submit();
    }

    private static void BeforeCamera(ScriptableRenderContext context, ref CameraData cameraData)
    {
        cameraName = cameraData.camera.name;
        Issue(context, $"Unity.Camera, {cameraName}");
    }

    private static void AfterCamera(ScriptableRenderContext context) => Issue(context, null);

    private static void BeforePass(ScriptableRenderContext context, ScriptableRenderPass renderPass)
    {
        (Type, RenderPassEvent, string) key = (renderPass.GetType(), renderPass.renderPassEvent, cameraName);
        if (!passNames.TryGetValue(key, out string name))
            passNames[key] = name = $"{NameOf(renderPass)}, {cameraName}";
        Issue(context, name);
    }

    private static void AfterPass(ScriptableRenderContext context) => Issue(context, null);

    // Without a name it ends the last one.
    private static void Issue(ScriptableRenderContext context, string name)
    {
        CommandBuffer commands = CommandBufferPool.Get();
        if (name != null)
            RenderDoc.Begin(commands, name);
        else
            RenderDoc.End(commands);
        context.ExecuteCommandBuffer(commands);
        CommandBufferPool.Release(commands);
    }

    // The type's name, and which one it is if a camera has several of that type.
    private static string NameOf(ScriptableRenderPass renderPass)
    {
        Type type = renderPass.GetType();
        // Unity's template for a new feature calls its pass that, and the game has many of them.
        string name = $"{OwnerOf(type)}.{(type is { Name: "CustomRenderPass", DeclaringType: { } feature } ? feature : type).Name}";
        return renderPass switch
        {
            DrawObjectsPass => name + (renderPass.renderPassEvent < RenderPassEvent.BeforeRenderingTransparents ? ", Opaques" : ", Transparents"),
            CopyDepthPass when renderPass.renderPassEvent < RenderPassEvent.BeforeRenderingOpaques => $"{name}, Decals",
            _ when type.DeclaringType == typeof(OutlineRenderObjectsFeature) => $"{name}, {outlineQueue.GetValue(renderPass)}s",
            _ => name,
        };
    }

    // Unity, CRC3D3 for the game, or else the name of the mod's DLL.
    private static string OwnerOf(Type type)
    {
        string name = type.Assembly.GetName().Name;
        // By name, not by path: a DLL that was patched before it was loaded has no path.
        if (!File.Exists(Path.Combine(Paths.ManagedPath, name + ".dll")))
            return name;
        return name.StartsWith("Unity", StringComparison.Ordinal) ? "Unity" : "CRC3D3";
    }
}
