using Dalamud.Game;
using Dalamud.Hooking;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using System;
using System.Runtime.InteropServices;

namespace LogRedirectorPlugin;

public sealed class Plugin : IDalamudPlugin
{
    public string Name => "ChatLog Redirector";

    private readonly IDalamudPluginInterface pluginInterface;
    private readonly IPluginLog pluginLog;
    private readonly IGameInteropProvider gameInterop;

    private delegate nint CreateFileWDelegate(nint lpFileName, uint dwDesiredAccess, uint dwShareMode, nint lpSecurityAttributes, uint dwCreationDisposition, uint dwFlagsAndAttributes, nint hTemplateFile);
    private readonly Hook<CreateFileWDelegate>? createFileWHook;

    public Plugin(
        IDalamudPluginInterface pluginInterface,
        IPluginLog pluginLog,
        IGameInteropProvider gameInterop)
    {
        this.pluginInterface = pluginInterface;
        this.pluginLog = pluginLog;
        this.gameInterop = gameInterop;

        try
        {
            var kernel32 = NativeLibrary.Load("kernel32.dll");
            var createFileWPtr = NativeLibrary.GetExport(kernel32, "CreateFileW");
            
            this.createFileWHook = this.gameInterop.HookFromAddress<CreateFileWDelegate>(createFileWPtr, CreateFileWDetour);
            this.createFileWHook.Enable();
            
            this.pluginLog.Info("LogRedirectorPlugin initialized and CreateFileW hooked.");
        }
        catch (Exception ex)
        {
            this.pluginLog.Error(ex, "Failed to initialize LogRedirectorPlugin.");
        }
    }

    private nint CreateFileWDetour(nint lpFileName, uint dwDesiredAccess, uint dwShareMode, nint lpSecurityAttributes, uint dwCreationDisposition, uint dwFlagsAndAttributes, nint hTemplateFile)
    {
        try
        {
            if (lpFileName != nint.Zero)
            {
                var path = Marshal.PtrToStringUni(lpFileName);
                if (path != null && 
                    path.Contains("FFXIV_CHR", StringComparison.OrdinalIgnoreCase) && 
                    path.Contains(@"\log\", StringComparison.OrdinalIgnoreCase) &&
                    path.EndsWith(".log", StringComparison.OrdinalIgnoreCase))
                {
                    // Redirect to NUL device
                    var nulPtr = Marshal.StringToHGlobalUni("NUL");
                    try 
                    {
                        return this.createFileWHook!.Original(nulPtr, dwDesiredAccess, dwShareMode, lpSecurityAttributes, dwCreationDisposition, dwFlagsAndAttributes, hTemplateFile);
                    }
                    finally 
                    {
                        Marshal.FreeHGlobal(nulPtr);
                    }
                }
            }
        }
        catch (Exception)
        {
            // Swallow exception to avoid game crash and log spam in extremely high-frequency hook
        }

        return this.createFileWHook!.Original(lpFileName, dwDesiredAccess, dwShareMode, lpSecurityAttributes, dwCreationDisposition, dwFlagsAndAttributes, hTemplateFile);
    }

    public void Dispose()
    {
        this.createFileWHook?.Disable();
        this.createFileWHook?.Dispose();
        this.pluginLog.Info("LogRedirectorPlugin disposed.");
    }
}
