using System;
using System.Runtime.InteropServices;

namespace CRC3D3_RenderDoc;

/// <summary>Direct3D 11's own events, which tools like RenderDoc show as a tree. Called through the interfaces' function tables.</summary>
internal static unsafe class Annotations
{
    // Places in the function tables, from d3d11.h and d3d11_1.h.
    private const int DeviceOfResource = 3, ContextOfDevice = 40, BeginEvent = 3, EndEvent = 4, GetStatus = 6;

    private static readonly Guid ID3DUserDefinedAnnotation = new("b2daad8b-03d4-4dbf-95eb-32ab4b63d0ab");

    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate void RenderEventFunction(int id, IntPtr name);

    // Kept for good: recorded commands point at it.
    private static readonly RenderEventFunction onRenderEvent = OnRenderEvent;

    private static IntPtr annotation;

    /// <summary>For CommandBuffer.IssuePluginEventAndData. The data is the name in UTF-16, or null to end the last event.</summary>
    public static IntPtr RenderEvent { get; } = Marshal.GetFunctionPointerForDelegate(onRenderEvent);

    /// <summary>Direct3D's own answer to whether a tool is capturing the game. Only after Open.</summary>
    public static bool HasTool => Call(annotation, GetStatus) != 0;

    /// <summary>Takes any resource of the device, such as a texture. Never released: there is one device.</summary>
    public static void Open(IntPtr resource)
    {
        IntPtr device = GetInterface(resource, DeviceOfResource);
        IntPtr context = GetInterface(device, ContextOfDevice);
        Guid id = ID3DUserDefinedAnnotation;
        Marshal.ThrowExceptionForHR(Marshal.QueryInterface(context, ref id, out annotation));
        Marshal.Release(context);
        Marshal.Release(device);
    }

    private static void OnRenderEvent(int id, IntPtr name)
    {
        if (name != IntPtr.Zero)
            Call(annotation, BeginEvent, name);
        else
            Call(annotation, EndEvent);
    }

    private static IntPtr Function(IntPtr instance, int place) => (*(IntPtr**)instance)[place];

    // One for each signature: void F(IUnknown**), int F() and int F(LPCWSTR).
    private static IntPtr GetInterface(IntPtr instance, int place)
    {
        IntPtr result;
        ((delegate* unmanaged[Stdcall]<IntPtr, IntPtr*, void>)Function(instance, place))(instance, &result);
        return result;
    }

    private static int Call(IntPtr instance, int place) =>
        ((delegate* unmanaged[Stdcall]<IntPtr, int>)Function(instance, place))(instance);

    private static int Call(IntPtr instance, int place, IntPtr text) =>
        ((delegate* unmanaged[Stdcall]<IntPtr, IntPtr, int>)Function(instance, place))(instance, text);
}
