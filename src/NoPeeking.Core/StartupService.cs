using System.Runtime.Versioning;
using Microsoft.Win32;

namespace NoPeeking.Core;

/// <summary>Liga/desliga a abertura automática no login via HKCU\...\Run (sem admin).</summary>
[SupportedOSPlatform("windows")]
public static class StartupService
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "NoPeeking";
    public const string MinimizedArg = "--minimized";

    /// <summary>Comando gravado no registro, ou null se o exe não for o NoPeeking.exe (ex.: dotnet run).</summary>
    public static string? BuildCommand(string? exePath)
    {
        if (string.IsNullOrEmpty(exePath)) return null;
        if (!Path.GetFileName(exePath).Equals("NoPeeking.exe", StringComparison.OrdinalIgnoreCase)) return null;
        return $"\"{exePath}\" {MinimizedArg}";
    }

    public static bool IsSupported => BuildCommand(Environment.ProcessPath) != null;

    public static bool IsEnabled()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKey);
            return key?.GetValue(ValueName) is string;
        }
        catch { return false; }
    }

    public static bool SetEnabled(bool enabled)
    {
        try
        {
            using var key = Registry.CurrentUser.CreateSubKey(RunKey);
            if (enabled)
            {
                string? cmd = BuildCommand(Environment.ProcessPath);
                if (cmd == null) return false;
                key.SetValue(ValueName, cmd);
            }
            else
            {
                key.DeleteValue(ValueName, throwOnMissingValue: false);
            }
            return true;
        }
        catch { return false; }
    }

    /// <summary>Se estava habilitado e o exe mudou de pasta, atualiza o caminho gravado.</summary>
    public static void RefreshPath()
    {
        try
        {
            string? expected = BuildCommand(Environment.ProcessPath);
            if (expected == null) return;
            using var key = Registry.CurrentUser.OpenSubKey(RunKey, writable: true);
            if (key?.GetValue(ValueName) is string current && current != expected)
                key.SetValue(ValueName, expected);
        }
        catch { /* melhor esforço */ }
    }
}
