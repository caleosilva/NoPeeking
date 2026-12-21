using System;
using System.Windows;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace NoPeeking.App;

/// <summary>Pílula central que aparece ~1,2 s ao usar um atalho. Nunca recebe foco nem cliques.</summary>
public partial class HudWindow : Window
{
    private readonly DispatcherTimer _timer = new();

    public HudWindow()
    {
        InitializeComponent();
        Opacity = 0;
        Win32.AddExStyle(this, Win32.WS_EX_NOACTIVATE | Win32.WS_EX_TRANSPARENT | Win32.WS_EX_TOOLWINDOW);
        _timer.Tick += (_, _) => { _timer.Stop(); FadeOut(); };
    }

    public void ShowStatus(string windowName, int percent, bool hidden)
    {
        NameText.Text = windowName;
        PercentText.Text = hidden ? "Oculta" : $"{percent}%";
        FillScale.ScaleX = hidden ? 0 : percent / 100.0;
        Present(TimeSpan.FromMilliseconds(1200));
    }

    public void ShowMessage(string message)
    {
        NameText.Text = message;
        PercentText.Text = "";
        FillScale.ScaleX = 0;
        Present(TimeSpan.FromMilliseconds(2800));
    }

    private void Present(TimeSpan duration)
    {
        var area = SystemParameters.WorkArea;
        Left = area.Left + (area.Width - Width) / 2;
        Top = area.Top + (area.Height - Height) / 2;

        if (!IsVisible) Show();
        BeginAnimation(OpacityProperty, new DoubleAnimation(1, TimeSpan.FromMilliseconds(150)));

        _timer.Stop();
        _timer.Interval = duration;
        _timer.Start();
    }

    private void FadeOut()
    {
        var fade = new DoubleAnimation(0, TimeSpan.FromMilliseconds(300));
        fade.Completed += (_, _) => { if (Opacity == 0) Hide(); };
        BeginAnimation(OpacityProperty, fade);
    }
}
