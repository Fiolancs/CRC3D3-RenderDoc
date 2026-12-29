using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Xml.Linq;
using CRC3D3_RenderDoc;

/// <summary>Records events on another thread, as Unity does, captures them with RenderDoc, and reads them back from the capture.</summary>
internal static unsafe class AnnotationsTest
{
    private const string Folder = @"C:\Program Files\RenderDoc\";
    // Places in RENDERDOC_API_1_0_0, from renderdoc_app.h, and in the function table of ID3D11Device.
    private const int ApiVersion = 10000, SetPath = 11, StartCapture = 19, EndCapture = 21, CreateBuffer = 3;

    [DllImport("kernel32", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr LoadLibraryW(string path);

    [DllImport("kernel32", CharSet = CharSet.Ansi, ExactSpelling = true)]
    private static extern IntPtr GetProcAddress(IntPtr library, string name);

    [DllImport("d3d11")]
    private static extern int D3D11CreateDevice(IntPtr adapter, int driver, IntPtr software, uint flags, IntPtr levels, uint levelCount,
        uint sdk, out IntPtr device, out int level, out IntPtr context);

    private static int Main()
    {
        // Before Direct3D is used, like the patcher does it.
        IntPtr library = LoadLibraryW(Folder + "renderdoc.dll");
        IntPtr* api;
        int found = ((delegate* unmanaged[Cdecl]<int, IntPtr**, int>)GetProcAddress(library, "RENDERDOC_GetAPI"))(ApiVersion, &api);
        Console.WriteLine($"RenderDoc {library != IntPtr.Zero}, interface {found}");

        Marshal.ThrowExceptionForHR(D3D11CreateDevice(IntPtr.Zero, 1, IntPtr.Zero, 0, IntPtr.Zero, 0, 7, out IntPtr device, out int level, out _));
        int* description = stackalloc int[] { 256, 0, 1, 0, 0, 0 }; // a vertex buffer
        IntPtr buffer;
        Marshal.ThrowExceptionForHR(((delegate* unmanaged[Stdcall]<IntPtr, int*, IntPtr, IntPtr*, int>)(*(IntPtr**)device)[CreateBuffer])(device, description, IntPtr.Zero, &buffer));
        Console.WriteLine($"Direct3D {level:x}");

        string path = Path.Combine(Path.GetTempPath(), "CRC3D3_RenderDoc_test_" + Process.GetCurrentProcess().Id);
        IntPtr pathText = Marshal.StringToHGlobalAnsi(path);
        ((delegate* unmanaged[Cdecl]<IntPtr, void>)api[SetPath])(pathText);

        Annotations.Open(buffer);
        bool hasTool = Annotations.HasTool;
        Console.WriteLine($"RenderDoc reported as a tool: {hasTool}");
        delegate* unmanaged[Stdcall]<int, IntPtr, void> render = (delegate* unmanaged[Stdcall]<int, IntPtr, void>)Annotations.RenderEvent;
        ((delegate* unmanaged[Cdecl]<IntPtr, IntPtr, void>)api[StartCapture])(IntPtr.Zero, IntPtr.Zero);
        // Null ends the last one. With a name that ANSI text would lose.
        string[] calls = ["Unity.Camera カメラ", "Unity.CopyDepthPass, Decals", null, "CRC3D3.Outline", null, null, "Unity.PostLateUpdate.VFXUpdate", null];
        Thread thread = new(() =>
        {
            foreach (string call in calls)
                render(0, call == null ? IntPtr.Zero : Marshal.StringToHGlobalUni(call));
        });
        thread.Start();
        thread.Join();
        uint captured = ((delegate* unmanaged[Cdecl]<IntPtr, IntPtr, uint>)api[EndCapture])(IntPtr.Zero, IntPtr.Zero);

        string capture = Directory.GetFiles(Path.GetTempPath(), Path.GetFileName(path) + "*.rdc").SingleOrDefault();
        Console.WriteLine($"captured {captured}: {capture}");
        if (capture == null)
            return 1;
        string xml = capture + ".xml";
        Process.Start(new ProcessStartInfo(Folder + "renderdoccmd.exe", $"convert -f \"{capture}\" -o \"{xml}\" -c xml") { UseShellExecute = false }).WaitForExit();
        List<string> events = [.. XDocument.Load(xml).Descendants("chunk").Select(Describe).Where(text => text != "")];
        File.Delete(capture);
        File.Delete(xml);

        bool same = events.SequenceEqual(calls.Select(call => call ?? "end"));
        Console.WriteLine($"in the capture: {string.Join(" | ", events)}");
        Console.WriteLine(same && hasTool ? "PASS" : $"FAIL, expected a tool and: {string.Join(" | ", calls.Select(call => call ?? "end"))}");
        return same && hasTool ? 0 : 1;
    }

    private static string Describe(XElement chunk)
    {
        string name = (string)chunk.Attribute("name");
        if (name.EndsWith("BeginEvent", StringComparison.Ordinal))
            return chunk.Elements("string").First().Value;
        return name.EndsWith("EndEvent", StringComparison.Ordinal) ? "end" : "";
    }
}
