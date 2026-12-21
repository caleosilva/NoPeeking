using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows.Interop;
using NoPeeking.Core;

namespace NoPeeking.App;

/// <summary>Atalhos globais via RegisterHotKey, recebidos numa janela só de mensagens.</summary>
public sealed class HotkeyService : IDisposable
{
    private const int WM_HOTKEY = 0x0312;
    private const int ProbeId = 0x7FF0;
    private const int ERROR_HOTKEY_ALREADY_REGISTERED = 1409;

    private static readonly IntPtr HWND_MESSAGE = new(-3);

    private readonly HwndSource _source;
    private readonly Dictionary<int, Action> _actions = new();

    public HotkeyService()
    {
        _source = new HwndSource(new HwndSourceParameters("NoPeekingHotkeys") { ParentWindow = HWND_MESSAGE });
        _source.AddHook(WndProc);
    }

    /// <summary>Registra (ou troca) o atalho do id. Retorna false se houver conflito.</summary>
    public bool Register(int id, Shortcut shortcut, Action action)
    {
        Unregister(id);
        if (!Win32.RegisterHotKey(_source.Handle, id, (uint)shortcut.Modifiers, (uint)shortcut.Key))
            return false;
        _actions[id] = action;
        return true;
    }

    public void Unregister(int id)
    {
        if (_actions.Remove(id)) Win32.UnregisterHotKey(_source.Handle, id);
    }

    /// <summary>Testa se a combinação está livre (registra e desregistra na hora).</summary>
    public bool IsAvailable(Shortcut shortcut)
    {
        if (!Win32.RegisterHotKey(_source.Handle, ProbeId, (uint)shortcut.Modifiers, (uint)shortcut.Key))
            return false;
        Win32.UnregisterHotKey(_source.Handle, ProbeId);
        return true;
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WM_HOTKEY && _actions.TryGetValue(wParam.ToInt32(), out var action))
        {
            action();
            handled = true;
        }
        return IntPtr.Zero;
    }

    public void Dispose()
    {
        foreach (var id in new List<int>(_actions.Keys)) Unregister(id);
        _source.Dispose();
    }
}
