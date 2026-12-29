using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.LowLevel;
using UnityEngine.PlayerLoop;
using UnityEngine.Rendering;

namespace CRC3D3_RenderDoc;

/// <summary>Names the compute passes that Unity runs before the first camera: particles and skinning.</summary>
internal static class ComputePassNames
{
    private struct Marker { }

    private static readonly Type[] steps = [typeof(PostLateUpdate.VFXUpdate), typeof(PostLateUpdate.UpdateAllSkinnedMeshes)];

    public static void Start() => RenderPipelineManager.beginContextRendering += Install;

    // On the first frame: by then the game has added its own steps, which would otherwise end up inside a name.
    private static void Install(ScriptableRenderContext context, List<Camera> cameras)
    {
        RenderPipelineManager.beginContextRendering -= Install;
        PlayerLoopSystem loop = PlayerLoop.GetCurrentPlayerLoop();
        int last = Array.FindIndex(loop.subSystemList, phase => phase.type == typeof(PostLateUpdate));
        loop.subSystemList[last].subSystemList = [.. loop.subSystemList[last].subSystemList.SelectMany(WithName)];
        PlayerLoop.SetPlayerLoop(loop);
    }

    // Beside the step, not around it, so that whoever looks for a step by its type still finds it.
    private static IEnumerable<PlayerLoopSystem> WithName(PlayerLoopSystem step)
    {
        if (!steps.Contains(step.type))
            return [step];
        string name = $"Unity.PostLateUpdate.{step.type.Name}";
        return [Beside(commands => RenderDoc.Begin(commands, name)), step, Beside(RenderDoc.End)];
    }

    private static PlayerLoopSystem Beside(Action<CommandBuffer> record)
    {
        // Always the same commands.
        CommandBuffer commands = new();
        record(commands);
        return new() { type = typeof(Marker), updateDelegate = () => Graphics.ExecuteCommandBuffer(commands) };
    }
}
