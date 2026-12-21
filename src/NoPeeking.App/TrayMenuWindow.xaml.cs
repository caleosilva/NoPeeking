using System;
using System.Windows;
using NoPeeking.Core;

namespace NoPeeking.App;

/// <summary>Menu da bandeja (280 px, itens de 44 px), desenhado em WPF para seguir o visual escuro.</summary>
public partial class TrayMenuWindow : Window
{
    private readonly App _app;

    public TrayMenuWindow(App app)
    {
        InitializeComponent();
        _app = app;
    }

    public void ShowMenu()
    {
        var c = _app.Controller;
        NameText.Text = c.Target?.Title ?? "Nenhuma janela selecionada";
        PercentText.Text = c.Target == null ? "" : c.Hidden ? "Oculta" : $"{c.Percent}%";
        FillScale.ScaleX = c.Target == null || c.Hidden ? 0 : c.Percent / 100.0;
        ToggleText.Text = c.Hidden ? "Mostrar janela" : "Sumir janela";
        ToggleKbd.Content = Ui.Kbd(_app.Config.Toggle);
        ToggleRow.IsEnabled = c.Target != null;
        StartupCheck.Visibility = _app.StartWithWindows ? Visibility.Visible : Visibility.Collapsed;

        UpdateLayout();
        var area = SystemParameters.WorkArea;
        Left = area.Right - Width - 4;
        Top = area.Bottom - ActualHeight - 4;
        Show();
        Activate();
    }

    private void OnDeactivated(object? sender, EventArgs e) => Hide();

    private void OnToggle(object sender, RoutedEventArgs e) { Hide(); _app.Controller.ToggleHidden(); }
    private void OnRestore(object sender, RoutedEventArgs e) { Hide(); _app.Controller.RestoreTarget(); }
    private void OnStartup(object sender, RoutedEventArgs e) { Hide(); _app.ToggleStartWithWindows(); }
    private void OnOpen(object sender, RoutedEventArgs e) { Hide(); _app.ShowBar(); }
    private void OnExit(object sender, RoutedEventArgs e) { Hide(); _app.ExitApp(); }
}
