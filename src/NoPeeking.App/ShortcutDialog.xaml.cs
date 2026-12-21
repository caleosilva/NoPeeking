using System;
using System.Windows;
using System.Windows.Input;
using NoPeeking.Core;

namespace NoPeeking.App;

public partial class ShortcutDialog : Window
{
    private readonly Func<Shortcut, string?> _validate;
    private Shortcut _candidate;

    public Shortcut Result => _candidate;

    /// <param name="validate">Retorna a mensagem de erro (conflito) ou null se o atalho é válido.</param>
    public ShortcutDialog(string actionName, Shortcut current, Func<Shortcut, string?> validate)
    {
        InitializeComponent();
        ActionText.Text = actionName;
        _candidate = current;
        _validate = validate;
        ShowKeys();
        SaveButton.IsEnabled = false;
    }

    private void ShowKeys() => KeysHost.Content = Ui.Kbd(_candidate);

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        Key key = e.Key == Key.System ? e.SystemKey : e.Key;
        if (key is Key.LeftCtrl or Key.RightCtrl or Key.LeftAlt or Key.RightAlt or Key.LeftShift
            or Key.RightShift or Key.LWin or Key.RWin or Key.None)
            return;

        var mods = ShortcutModifiers.None;
        if (Keyboard.Modifiers.HasFlag(ModifierKeys.Control)) mods |= ShortcutModifiers.Ctrl;
        if (Keyboard.Modifiers.HasFlag(ModifierKeys.Alt)) mods |= ShortcutModifiers.Alt;
        if (Keyboard.Modifiers.HasFlag(ModifierKeys.Shift)) mods |= ShortcutModifiers.Shift;
        if (Keyboard.Modifiers.HasFlag(ModifierKeys.Windows)) mods |= ShortcutModifiers.Win;

        // Sem modificador, deixa Tab/Enter/Esc funcionarem normalmente no diálogo.
        if (mods == ShortcutModifiers.None) return;

        e.Handled = true;
        _candidate = new Shortcut(mods, KeyInterop.VirtualKeyFromKey(key));
        ShowKeys();
        ErrorText.Visibility = Visibility.Collapsed;
        SaveButton.IsEnabled = true;
    }

    private void OnSave(object sender, RoutedEventArgs e)
    {
        string? error = _validate(_candidate);
        if (error != null)
        {
            ErrorText.Text = error;
            ErrorText.Visibility = Visibility.Visible;
            return;
        }
        DialogResult = true;
    }
}
