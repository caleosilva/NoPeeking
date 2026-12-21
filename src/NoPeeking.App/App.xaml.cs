using System;
using System.Threading;
using System.Windows;
using NoPeeking.Core;

namespace NoPeeking.App;

public partial class App : Application
{
    private const int IdIncrease = 1, IdDecrease = 2, IdToggle = 3, IdOpenBar = 4, IdSelectCurrent = 5, IdQuit = 6, IdMinimizeBar = 7;

    private Mutex? _mutex;
    private HotkeyService? _hotkeys;
    private BarWindow? _bar;
    private HudWindow? _hud;
    private TrayMenuWindow? _trayMenu;
    private System.Windows.Forms.NotifyIcon? _tray;
    private bool _exiting;

    public AppConfig Config { get; private set; } = new();
    public WindowService WindowSvc { get; } = new();
    public OpacityController Controller { get; private set; } = null!;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _mutex = new Mutex(true, "NoPeeking.SingleInstance", out bool first);
        if (!first)
        {
            // Já há uma instância na bandeja: pede para ela abrir a barra e sai.
            try { EventWaitHandle.OpenExisting(ShowEventName).Set(); } catch { /* instância ainda iniciando */ }
            Shutdown();
            return;
        }
        StartShowListener();

        // Segurança: qualquer saída (normal, erro, logoff) devolve as janelas ao normal.
        AppDomain.CurrentDomain.UnhandledException += (_, _) => SafeRestore();
        AppDomain.CurrentDomain.ProcessExit += (_, _) => SafeRestore();
        DispatcherUnhandledException += (_, _) => SafeRestore();
        SessionEnding += (_, _) => SafeRestore();

        Config = AppConfig.Load();
        Controller = new OpacityController(WindowSvc, Config);

        _hud = new HudWindow();
        _bar = new BarWindow(this);
        _trayMenu = new TrayMenuWindow(this);

        Controller.Changed += OnControllerChanged;

        _hotkeys = new HotkeyService();
        RegisterAllHotkeys();

        CreateTray();

        if (Array.IndexOf(e.Args, StartupService.MinimizedArg) >= 0)
            _hud.ShowMessage($"NoPeeking na bandeja — {Config.OpenBar.Display} abre a barra");
        else
            _bar.Show();

        StartupService.RefreshPath();
    }

    // ---------- instância única ----------

    private const string ShowEventName = "NoPeeking.ShowBar";
    private EventWaitHandle? _showEvent;

    private void StartShowListener()
    {
        _showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ShowEventName);
        var thread = new Thread(() =>
        {
            while (_showEvent.WaitOne())
            {
                if (_exiting) return;
                Dispatcher.BeginInvoke(ShowBar);
            }
        }) { IsBackground = true, Name = "NoPeeking.ShowListener" };
        thread.Start();
    }

    // ---------- iniciar com o Windows ----------

    public bool StartWithWindows => StartupService.IsEnabled();

    public void ToggleStartWithWindows()
    {
        if (!StartupService.IsSupported)
        {
            _hud!.ShowMessage("Disponível só no NoPeeking.exe publicado, não ao rodar com dotnet run.");
            return;
        }
        StartupService.SetEnabled(!StartupService.IsEnabled());
    }

    // ---------- atalhos ----------

    private void RegisterAllHotkeys()
    {
        var failed = new System.Collections.Generic.List<string>();
        if (!_hotkeys!.Register(IdIncrease, Config.Increase, () => { Controller.Increase(); ShowHud(); }))
            failed.Add(Config.Increase.Display);
        if (!_hotkeys.Register(IdDecrease, Config.Decrease, () => { Controller.Decrease(); ShowHud(); }))
            failed.Add(Config.Decrease.Display);
        if (!_hotkeys.Register(IdToggle, Config.Toggle, () => { Controller.ToggleHidden(); ShowHud(); }))
            failed.Add(Config.Toggle.Display);
        if (!_hotkeys.Register(IdOpenBar, Config.OpenBar, ShowBar))
            failed.Add(Config.OpenBar.Display);
        if (!_hotkeys.Register(IdSelectCurrent, Config.SelectCurrent, SelectForegroundWindow))
            failed.Add(Config.SelectCurrent.Display);
        // BeginInvoke: ExitApp descarta o HotkeyService, o que não pode ocorrer dentro do próprio WndProc.
        if (!_hotkeys.Register(IdQuit, Config.Quit, () => Dispatcher.BeginInvoke(ExitApp)))
            failed.Add(Config.Quit.Display);
        if (!_hotkeys.Register(IdMinimizeBar, Config.MinimizeBar, () => _bar!.Collapse()))
            failed.Add(Config.MinimizeBar.Display);

        if (failed.Count > 0)
            _hud!.ShowMessage($"Atalho em conflito: {string.Join(", ", failed)}. Use \"Alterar atalho\".");
    }

    /// <summary>Ctrl+Alt+A: usa a janela em primeiro plano como alvo.</summary>
    private void SelectForegroundWindow()
    {
        var info = WindowSvc.GetForegroundWindowInfo();
        if (info == null)
        {
            _hud!.ShowMessage("Não foi possível selecionar esta janela.");
            return;
        }
        Controller.SelectTarget(info);
        ShowHud();
    }

    public void ChangeShortcut(ShortcutAction action)
    {
        var (name, current) = action switch
        {
            ShortcutAction.Increase => ("Aumentar opacidade", Config.Increase),
            ShortcutAction.Decrease => ("Diminuir opacidade", Config.Decrease),
            ShortcutAction.OpenBar => ("Abrir a barra", Config.OpenBar),
            ShortcutAction.SelectCurrent => ("Selecionar janela atual", Config.SelectCurrent),
            ShortcutAction.Quit => ("Sair do NoPeeking", Config.Quit),
            ShortcutAction.MinimizeBar => ("Minimizar a barra", Config.MinimizeBar),
            _ => ("Sumir / mostrar janela", Config.Toggle),
        };

        string? Validate(Shortcut candidate)
        {
            if (candidate == current) return null;
            foreach (var other in new[] { Config.Increase, Config.Decrease, Config.Toggle, Config.OpenBar, Config.SelectCurrent, Config.Quit, Config.MinimizeBar })
                if (other == candidate) return "Esta combinação já é usada por outra ação do NoPeeking.";
            // Libera o atual para o teste não colidir com o próprio NoPeeking.
            return _hotkeys!.IsAvailable(candidate)
                ? null
                : "Combinação em uso por outro programa ou pelo Windows. Escolha outra.";
        }

        var dialog = new ShortcutDialog(name, current, Validate);
        if (dialog.ShowDialog() != true) return;

        switch (action)
        {
            case ShortcutAction.Increase: Config.Increase = dialog.Result; break;
            case ShortcutAction.Decrease: Config.Decrease = dialog.Result; break;
            case ShortcutAction.OpenBar: Config.OpenBar = dialog.Result; break;
            case ShortcutAction.SelectCurrent: Config.SelectCurrent = dialog.Result; break;
            case ShortcutAction.Quit: Config.Quit = dialog.Result; break;
            case ShortcutAction.MinimizeBar: Config.MinimizeBar = dialog.Result; break;
            default: Config.Toggle = dialog.Result; break;
        }
        RegisterAllHotkeys();
        SaveConfig();
        _bar!.UpdateUi();
    }

    // ---------- HUD / estado ----------

    public void ShowHud()
    {
        if (Controller.LastError != null) { _hud!.ShowMessage(Controller.LastError); return; }
        if (Controller.Target == null) { _hud!.ShowMessage("Escolha uma janela na barra do NoPeeking."); return; }
        _hud!.ShowStatus(Controller.Target.Title, Controller.Percent, Controller.Hidden);
    }

    private void OnControllerChanged()
    {
        _bar?.UpdateUi();
        if (Controller.LastError != null) _hud?.ShowMessage(Controller.LastError);
    }

    public void ShowBar()
    {
        _bar!.Expand();
    }

    public void SaveConfig()
    {
        try { Config.Save(); } catch { /* sem permissão de escrita: ignora */ }
    }

    // ---------- bandeja ----------

    private void CreateTray()
    {
        _tray = new System.Windows.Forms.NotifyIcon
        {
            Icon = Ui.CreateTrayIcon(),
            Text = "NoPeeking",
            Visible = true,
        };
        _tray.MouseUp += (_, e) =>
        {
            if (e.Button is System.Windows.Forms.MouseButtons.Left or System.Windows.Forms.MouseButtons.Right)
                Dispatcher.Invoke(() => _trayMenu!.ShowMenu());
        };
        _tray.DoubleClick += (_, _) => Dispatcher.Invoke(ShowBar);
    }

    // ---------- saída ----------

    private void SafeRestore()
    {
        try { Controller?.RestoreAll(); } catch { /* melhor esforço */ }
    }

    public void ExitApp()
    {
        if (_exiting) return;
        _exiting = true;
        SafeRestore();
        SaveConfig();
        _hotkeys?.Dispose();
        if (_tray != null) { _tray.Visible = false; _tray.Dispose(); }
        _showEvent?.Set(); // acorda a thread de escuta para ela terminar
        _mutex?.ReleaseMutex();
        Shutdown();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        if (!_exiting) SafeRestore();
        base.OnExit(e);
    }
}
