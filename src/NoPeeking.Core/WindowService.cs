using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using static NoPeeking.Core.NativeMethods;

namespace NoPeeking.Core;

public sealed class WindowOpResult
{
    public bool Ok { get; init; }
    public string? Error { get; init; }
    public static WindowOpResult Success { get; } = new() { Ok = true };
    public static WindowOpResult Fail(string error) => new() { Error = error };
}

/// <summary>Enumera janelas e altera/restaura a opacidade, lembrando o estilo original de cada uma.</summary>
public sealed class WindowService
{
    private readonly Dictionary<IntPtr, long> _originalStyles = new();
    private readonly object _lock = new();

    public IReadOnlyList<WindowInfo> ListWindows(IEnumerable<IntPtr>? exclude = null)
    {
        var skip = new HashSet<IntPtr>(exclude ?? Array.Empty<IntPtr>());
        var result = new List<WindowInfo>();

        EnumWindows((hWnd, _) =>
        {
            if (skip.Contains(hWnd) || !IsWindowVisible(hWnd)) return true;
            if (GetWindow(hWnd, GW_OWNER) != IntPtr.Zero) return true;
            if ((GetWindowLongPtr(hWnd, GWL_EXSTYLE).ToInt64() & WS_EX_TOOLWINDOW) != 0) return true;
            if (DwmGetWindowAttribute(hWnd, DWMWA_CLOAKED, out int cloaked, sizeof(int)) == 0 && cloaked != 0) return true;

            int len = GetWindowTextLengthW(hWnd);
            if (len == 0) return true;
            var sb = new StringBuilder(len + 1);
            GetWindowTextW(hWnd, sb, sb.Capacity);
            string title = sb.ToString();
            if (string.IsNullOrWhiteSpace(title)) return true;

            GetWindowThreadProcessId(hWnd, out uint pid);
            if (pid == (uint)Environment.ProcessId) return true; // janelas do próprio NoPeeking

            result.Add(new WindowInfo(hWnd, title, GetProcessName(pid), GetExePath(pid)));
            return true;
        }, IntPtr.Zero);

        return result;
    }

    private static string GetProcessName(uint pid)
    {
        try
        {
            using var p = Process.GetProcessById((int)pid);
            return p.ProcessName;
        }
        catch { return "?"; }
    }

    /// <summary>Janela em primeiro plano agora, ou null se não for selecionável (sem título, desktop ou do próprio NoPeeking).</summary>
    public WindowInfo? GetForegroundWindowInfo()
    {
        IntPtr hWnd = GetForegroundWindow();
        if (hWnd == IntPtr.Zero || !IsWindow(hWnd)) return null;

        int len = GetWindowTextLengthW(hWnd);
        if (len == 0) return null;
        var sb = new StringBuilder(len + 1);
        GetWindowTextW(hWnd, sb, sb.Capacity);
        string title = sb.ToString();
        if (string.IsNullOrWhiteSpace(title)) return null;

        GetWindowThreadProcessId(hWnd, out uint pid);
        if (pid == (uint)Environment.ProcessId) return null;

        return new WindowInfo(hWnd, title, GetProcessName(pid), GetExePath(pid));
    }

    private static string? GetExePath(uint pid)
    {
        IntPtr h = OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION, false, pid);
        if (h == IntPtr.Zero) return null;
        try
        {
            var sb = new StringBuilder(1024);
            int size = sb.Capacity;
            return QueryFullProcessImageNameW(h, 0, sb, ref size) ? sb.ToString() : null;
        }
        finally { CloseHandle(h); }
    }

    public bool IsValid(IntPtr hWnd) => hWnd != IntPtr.Zero && IsWindow(hWnd);

    /// <summary>Aplica opacidade (10–100). 100 restaura a janela. hidden=true zera o alpha e, se pedido, deixa cliques atravessarem.</summary>
    public WindowOpResult Apply(IntPtr hWnd, int percent, bool hidden = false, bool clickThroughWhenHidden = true)
    {
        if (!IsValid(hWnd)) return WindowOpResult.Fail("A janela não existe mais.");

        lock (_lock)
        {
            if (!hidden && OpacityMath.Clamp(percent) == 100)
                return Restore(hWnd);

            long current = GetWindowLongPtr(hWnd, GWL_EXSTYLE).ToInt64();
            if (!_originalStyles.ContainsKey(hWnd))
                _originalStyles[hWnd] = current;
            long original = _originalStyles[hWnd];

            long style = current | WS_EX_LAYERED;
            if (hidden && clickThroughWhenHidden) style |= WS_EX_TRANSPARENT;
            else if ((original & WS_EX_TRANSPARENT) == 0) style &= ~WS_EX_TRANSPARENT;

            Marshal.SetLastPInvokeError(0);
            SetWindowLongPtr(hWnd, GWL_EXSTYLE, new IntPtr(style));
            if (Marshal.GetLastPInvokeError() == ERROR_ACCESS_DENIED)
            {
                _originalStyles.Remove(hWnd);
                return AccessDenied();
            }

            byte alpha = hidden ? (byte)0 : OpacityMath.ToAlpha(percent);
            if (!SetLayeredWindowAttributes(hWnd, 0, alpha, LWA_ALPHA))
            {
                int err = Marshal.GetLastPInvokeError();
                Restore(hWnd);
                return err == ERROR_ACCESS_DENIED
                    ? AccessDenied()
                    : WindowOpResult.Fail("Este aplicativo não aceita alteração de opacidade.");
            }
            return WindowOpResult.Success;
        }
    }

    public WindowOpResult Restore(IntPtr hWnd)
    {
        lock (_lock)
        {
            if (!_originalStyles.Remove(hWnd, out long original)) return WindowOpResult.Success;
            if (!IsWindow(hWnd)) return WindowOpResult.Success;

            // Sempre volta alpha 255; o estilo original só remove LAYERED se o app o adicionou.
            SetLayeredWindowAttributes(hWnd, 0, 255, LWA_ALPHA);
            SetWindowLongPtr(hWnd, GWL_EXSTYLE, new IntPtr(original));
            return WindowOpResult.Success;
        }
    }

    public void RestoreAll()
    {
        IntPtr[] handles;
        lock (_lock) handles = _originalStyles.Keys.ToArray();
        foreach (var h in handles) Restore(h);
    }

    private static WindowOpResult AccessDenied() =>
        WindowOpResult.Fail("Acesso negado. Janelas de apps em modo administrador exigem executar o NoPeeking como administrador.");
}
