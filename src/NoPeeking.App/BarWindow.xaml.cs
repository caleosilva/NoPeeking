using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using NoPeeking.Core;

namespace NoPeeking.App;

public enum ShortcutAction { Increase, Decrease, Toggle, OpenBar, SelectCurrent, Quit, MinimizeBar }

public partial class BarWindow : Window
{
    private const double ShadowMargin = 12;

    private readonly App _app;
    private bool _updating = true; // evita eventos do slider durante a montagem da tela
    private readonly Popup _pickerPopup;
    private readonly StackPanel _pickerList = new();
    private readonly Popup _settingsPopup;
    private readonly StackPanel _settingsList = new();

    public BarWindow(App app)
    {
        _app = app;
        InitializeComponent();

        // A barra nunca rouba o foco da janela em que a pessoa está trabalhando.
        Win32.AddExStyle(this, Win32.WS_EX_NOACTIVATE | Win32.WS_EX_TOOLWINDOW);

        WindowStartupLocation = WindowStartupLocation.Manual;
        RestorePosition();

        _pickerPopup = MakePopup(PickerButton, 280, _pickerList);
        _settingsPopup = MakePopup(SettingsButton, 320, _settingsList, PlacementMode.Left);

        // Detecta quando a janela alvo é fechada.
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1500) };
        timer.Tick += (_, _) => _app.Controller.Validate();
        timer.Start();

        _lastActive = DateTime.UtcNow;
        var idle = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
        idle.Tick += (_, _) => CheckIdle();
        idle.Start();

        UpdateUi();
    }

    // ---------- recolher / expandir ----------

    private static readonly TimeSpan IdleDelay = TimeSpan.FromSeconds(4);
    private bool _collapsed;
    private DateTime _lastActive;

    private void CheckIdle()
    {
        if (_collapsed || !_app.Config.AutoHideBar) return;
        if (IsMouseOver || _pickerPopup.IsOpen || _settingsPopup.IsOpen)
        {
            _lastActive = DateTime.UtcNow;
            return;
        }
        if (DateTime.UtcNow - _lastActive >= IdleDelay) Collapse();
    }

    public void Collapse()
    {
        if (_collapsed) return;
        _collapsed = true;
        // Os popups são janelas próprias: sem fechá-los, ficariam flutuando sem a barra.
        _pickerPopup.IsOpen = false;
        _settingsPopup.IsOpen = false;
        var fade = new System.Windows.Media.Animation.DoubleAnimation(0, TimeSpan.FromMilliseconds(200));
        fade.Completed += (_, _) => { if (_collapsed) Hide(); };
        BeginAnimation(OpacityProperty, fade);
    }

    /// <summary>Mostra a barra de novo (atalho Ctrl+Alt+O, bandeja).</summary>
    public void Expand()
    {
        _lastActive = DateTime.UtcNow;
        _collapsed = false;
        if (!IsVisible) Show();
        BeginAnimation(OpacityProperty, new System.Windows.Media.Animation.DoubleAnimation(1, TimeSpan.FromMilliseconds(200)));
    }

    // ---------- posição ----------

    private void RestorePosition()
    {
        var area = SystemParameters.WorkArea;
        double left = _app.Config.BarLeft ?? area.Left + (area.Width - Width) / 2;
        double top = _app.Config.BarTop ?? area.Top + 8 - ShadowMargin;

        var screen = new Rect(SystemParameters.VirtualScreenLeft, SystemParameters.VirtualScreenTop,
            SystemParameters.VirtualScreenWidth, SystemParameters.VirtualScreenHeight);
        left = Math.Clamp(left, screen.Left - ShadowMargin, screen.Right - Width + ShadowMargin);
        top = Math.Clamp(top, screen.Top - ShadowMargin, screen.Bottom - Height + ShadowMargin);
        Left = left;
        Top = top;
    }

    private void OnBarMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState != MouseButtonState.Pressed) return;
        try { DragMove(); } catch (InvalidOperationException) { return; }
        _app.Config.BarLeft = Left;
        _app.Config.BarTop = Top;
        _app.SaveConfig();
    }

    // ---------- estado -> UI ----------

    public void UpdateUi()
    {
        var c = _app.Controller;
        _updating = true;

        PickerTitle.Text = c.Target?.Title ?? "Escolher janela";
        Ui.FillTile(PickerSquare, c.Target, 20);

        OpacitySlider.Value = c.Percent;
        PercentText.Text = c.Hidden ? "Oculta" : $"{c.Percent}%";
        PercentText.FontSize = c.Hidden ? 14 : 18;

        HideButton.IsChecked = c.Hidden;
        HideLabel.Text = c.Hidden ? "Mostrar" : "Sumir";
        HideIcon.Text = c.Hidden ? "" : "";

        var cfg = _app.Config;
        MinusButton.ToolTip = $"Diminuir ({cfg.Decrease.Display})";
        PlusButton.ToolTip = $"Aumentar ({cfg.Increase.Display})";
        HideButton.ToolTip = (c.Hidden ? "Mostrar" : "Sumir") + $" ({cfg.Toggle.Display})";
        SettingsButton.ToolTip = "Atalhos e configurações";
        QuitButton.ToolTip = $"Sair ({cfg.Quit.Display})";
        MinimizeButton.ToolTip = $"Minimizar a barra ({cfg.MinimizeBar.Display})";
        PickerButton.ToolTip = c.Target == null ? "Escolher a janela alvo" : c.Target.Title;

        _updating = false;
    }

    // ---------- controle de opacidade ----------

    private void OnMinus(object sender, RoutedEventArgs e) { _app.Controller.Decrease(); _app.ShowHud(); }
    private void OnPlus(object sender, RoutedEventArgs e) { _app.Controller.Increase(); _app.ShowHud(); }

    private void OnSliderChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_updating) return;
        _app.Controller.SetPercent((int)Math.Round(e.NewValue));
    }

    private void OnMinimizeClick(object sender, RoutedEventArgs e) => Collapse();

    private void OnQuitClick(object sender, RoutedEventArgs e) => _app.ExitApp();

    private void OnHide(object sender, RoutedEventArgs e)
    {
        _app.Controller.ToggleHidden();
        _app.ShowHud();
        UpdateUi(); // o ToggleButton alterna sozinho; volta ao estado real
    }

    // ---------- popups ----------

    private static Popup MakePopup(FrameworkElement target, double width, StackPanel content,
                                   PlacementMode placement = PlacementMode.Bottom)
    {
        var box = new Border
        {
            Width = width + 24,
            Padding = new Thickness(12),
            Child = new Border
            {
                CornerRadius = new CornerRadius(8),
                Background = (Brush)Application.Current.FindResource("PanelBrush"),
                BorderBrush = (Brush)Application.Current.FindResource("StrokeBrush"),
                BorderThickness = new Thickness(1),
                Effect = (System.Windows.Media.Effects.Effect)Application.Current.FindResource("SoftShadow"),
                Padding = new Thickness(4),
                Child = content,
            },
        };
        return new Popup
        {
            PlacementTarget = target,
            Placement = placement,
            StaysOpen = false,
            AllowsTransparency = true,
            PopupAnimation = PopupAnimation.Fade,
            Child = box,
        };
    }

    private TextBlock Text(string text, double size = 14, Brush? brush = null, FontWeight? weight = null)
    {
        var t = new TextBlock
        {
            Text = text,
            FontSize = size,
            Foreground = brush ?? (Brush)FindResource("TextBrush"),
            TextTrimming = TextTrimming.CharacterEllipsis,
            FontFamily = (FontFamily)FindResource("UiFont"),
        };
        if (weight != null) t.FontWeight = weight.Value;
        return t;
    }

    private Button Row(UIElement content, double height, RoutedEventHandler click)
    {
        var b = new Button { Style = (Style)FindResource("RowButton"), Height = height, Content = content };
        b.Click += click;
        return b;
    }

    private void OnPickerClick(object sender, RoutedEventArgs e)
    {
        BuildPicker();
        _pickerPopup.VerticalOffset = 4;
        _pickerPopup.IsOpen = true;
    }

    private void BuildPicker()
    {
        _pickerList.Children.Clear();

        var header = new Grid { Margin = new Thickness(8, 0, 0, 0), Height = 44 };
        header.ColumnDefinitions.Add(new ColumnDefinition());
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var title = Text("Janelas abertas", 12, (Brush)FindResource("Text2Brush"));
        title.VerticalAlignment = VerticalAlignment.Center;
        header.Children.Add(title);
        var refresh = new Button
        {
            Style = (Style)FindResource("IconButton"),
            Content = "",
            ToolTip = "Atualizar lista",
        };
        System.Windows.Automation.AutomationProperties.SetName(refresh, "Atualizar lista");
        refresh.Click += (_, _) => BuildPicker();
        Grid.SetColumn(refresh, 1);
        header.Children.Add(refresh);
        _pickerList.Children.Add(header);

        var rows = new StackPanel();
        var current = _app.Controller.Target;
        var windows = _app.WindowSvc.ListWindows();
        if (windows.Count == 0)
            rows.Children.Add(new TextBlock { Text = "Nenhuma janela encontrada", Margin = new Thickness(8, 8, 8, 12),
                Foreground = (Brush)FindResource("Text2Brush") });

        foreach (var w in windows)
        {
            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grid.ColumnDefinitions.Add(new ColumnDefinition());
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var square = new Border { Width = 28, Height = 28, CornerRadius = new CornerRadius(6) };
            Ui.FillTile(square, w, 20);
            grid.Children.Add(square);

            var texts = new StackPanel { Margin = new Thickness(10, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center };
            texts.Children.Add(Text(w.Title));
            texts.Children.Add(Text(w.ProcessName, 12, (Brush)FindResource("Text2Brush")));
            Grid.SetColumn(texts, 1);
            grid.Children.Add(texts);

            if (current != null && current.Handle == w.Handle)
            {
                var check = new TextBlock
                {
                    Text = "", FontFamily = (FontFamily)FindResource("IconFont"), FontSize = 14,
                    Foreground = (Brush)FindResource("AccentBrush"), VerticalAlignment = VerticalAlignment.Center,
                };
                Grid.SetColumn(check, 2);
                grid.Children.Add(check);
            }

            var info = w;
            rows.Children.Add(Row(grid, 48, (_, _) =>
            {
                _pickerPopup.IsOpen = false;
                _app.Controller.SelectTarget(info);
                _app.ShowHud();
            }));
        }

        _pickerList.Children.Add(new ScrollViewer
        {
            MaxHeight = 336,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Content = rows,
        });
    }

    private void OnSettingsClick(object sender, RoutedEventArgs e)
    {
        BuildSettings();
        _settingsPopup.HorizontalOffset = -4;
        _settingsPopup.IsOpen = true;
    }

    private void BuildSettings()
    {
        _settingsList.Children.Clear();
        var cfg = _app.Config;

        var title = Text("Atalhos e configurações", 12, (Brush)FindResource("Text2Brush"));
        title.Margin = new Thickness(8, 12, 8, 6);
        _settingsList.Children.Add(title);

        void AddShortcut(string label, ShortcutAction action, Shortcut sc)
        {
            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition());
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var t = Text(label);
            t.VerticalAlignment = VerticalAlignment.Center;
            g.Children.Add(t);
            var kbd = Ui.Kbd(sc);
            Grid.SetColumn(kbd, 1);
            g.Children.Add(kbd);
            _settingsList.Children.Add(Row(g, 44, (_, _) =>
            {
                _settingsPopup.IsOpen = false;
                _app.ChangeShortcut(action);
            }));
        }

        AddShortcut("Aumentar opacidade", ShortcutAction.Increase, cfg.Increase);
        AddShortcut("Diminuir opacidade", ShortcutAction.Decrease, cfg.Decrease);
        AddShortcut("Sumir / mostrar", ShortcutAction.Toggle, cfg.Toggle);
        AddShortcut("Abrir a barra", ShortcutAction.OpenBar, cfg.OpenBar);
        AddShortcut("Selecionar janela atual", ShortcutAction.SelectCurrent, cfg.SelectCurrent);
        AddShortcut("Minimizar a barra", ShortcutAction.MinimizeBar, cfg.MinimizeBar);
        AddShortcut("Sair do NoPeeking", ShortcutAction.Quit, cfg.Quit);

        _settingsList.Children.Add(new Border
        {
            Height = 1, Margin = new Thickness(0, 4, 0, 4),
            Background = (Brush)FindResource("StrokeBrush"),
        });

        var click = new Grid();
        click.ColumnDefinitions.Add(new ColumnDefinition());
        click.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var ct = Text("Clique atravessa quando oculta");
        ct.VerticalAlignment = VerticalAlignment.Center;
        click.Children.Add(ct);
        if (cfg.ClickThroughWhenHidden)
        {
            var check = new TextBlock
            {
                Text = "", FontFamily = (FontFamily)FindResource("IconFont"),
                Foreground = (Brush)FindResource("AccentBrush"), VerticalAlignment = VerticalAlignment.Center,
            };
            Grid.SetColumn(check, 1);
            click.Children.Add(check);
        }
        _settingsList.Children.Add(Row(click, 44, (_, _) =>
        {
            cfg.ClickThroughWhenHidden = !cfg.ClickThroughWhenHidden;
            _app.SaveConfig();
            _settingsPopup.IsOpen = false; // vale a partir da próxima vez que a janela for ocultada
        }));

        var auto = new Grid();
        auto.ColumnDefinitions.Add(new ColumnDefinition());
        auto.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var at = Text("Ocultar a barra automaticamente");
        at.VerticalAlignment = VerticalAlignment.Center;
        auto.Children.Add(at);
        if (cfg.AutoHideBar)
        {
            var check = new TextBlock
            {
                Text = "", FontFamily = (FontFamily)FindResource("IconFont"),
                Foreground = (Brush)FindResource("AccentBrush"), VerticalAlignment = VerticalAlignment.Center,
            };
            Grid.SetColumn(check, 1);
            auto.Children.Add(check);
        }
        _settingsList.Children.Add(Row(auto, 44, (_, _) =>
        {
            cfg.AutoHideBar = !cfg.AutoHideBar;
            _app.SaveConfig();
            _settingsPopup.IsOpen = false;
            _lastActive = DateTime.UtcNow;
        }));

        var start = new Grid();
        start.ColumnDefinitions.Add(new ColumnDefinition());
        start.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var st = Text("Iniciar com o Windows");
        st.VerticalAlignment = VerticalAlignment.Center;
        start.Children.Add(st);
        if (_app.StartWithWindows)
        {
            var check = new TextBlock
            {
                Text = "", FontFamily = (FontFamily)FindResource("IconFont"),
                Foreground = (Brush)FindResource("AccentBrush"), VerticalAlignment = VerticalAlignment.Center,
            };
            Grid.SetColumn(check, 1);
            start.Children.Add(check);
        }
        _settingsList.Children.Add(Row(start, 44, (_, _) =>
        {
            _settingsPopup.IsOpen = false;
            _app.ToggleStartWithWindows();
        }));

        _settingsList.Children.Add(Row(Text("Restaurar todas as janelas"), 44, (_, _) =>
        {
            _settingsPopup.IsOpen = false;
            _app.Controller.RestoreAll();
            _app.Controller.SelectTarget(null);
        }));
    }
}
