namespace NoPeeking.Core;

/// <summary>Estado central: janela alvo, opacidade e visibilidade. Usado pela barra, atalhos e bandeja.</summary>
public sealed class OpacityController
{
    private readonly WindowService _windows;
    private readonly AppConfig _config;

    public OpacityController(WindowService windows, AppConfig config)
    {
        _windows = windows;
        _config = config;
        Percent = config.LastOpacity;
    }

    public WindowInfo? Target { get; private set; }
    public int Percent { get; private set; }
    public bool Hidden { get; private set; }
    public string? LastError { get; private set; }

    public event Action? Changed;

    public void SelectTarget(WindowInfo? target)
    {
        if (Target != null && (target == null || target.Handle != Target.Handle))
            _windows.Restore(Target.Handle);
        Target = target;
        Hidden = false;
        Reapply();
    }

    public void SetPercent(int percent)
    {
        Percent = OpacityMath.Clamp(percent);
        _config.LastOpacity = Percent;
        Hidden = false;
        Reapply();
    }

    public void Increase(int delta = 10) => SetPercent(OpacityMath.Step(Percent, delta));
    public void Decrease(int delta = 10) => SetPercent(OpacityMath.Step(Percent, -delta));

    public void ToggleHidden()
    {
        if (!EnsureTarget()) { Changed?.Invoke(); return; }
        Hidden = !Hidden;
        Reapply();
    }

    /// <summary>Devolve a janela alvo ao normal, sem mexer na última opacidade salva.</summary>
    public void RestoreTarget()
    {
        if (Target != null) _windows.Restore(Target.Handle);
        Hidden = false;
        LastError = null;
        Changed?.Invoke();
    }

    public void RestoreAll()
    {
        _windows.RestoreAll();
        Hidden = false;
    }

    /// <summary>Limpa a seleção se a janela alvo foi fechada.</summary>
    public void Validate()
    {
        if (Target != null && !_windows.IsValid(Target.Handle))
        {
            EnsureTarget();
            Changed?.Invoke();
        }
    }

    private bool EnsureTarget()
    {
        if (Target != null && !_windows.IsValid(Target.Handle))
        {
            Target = null;
            Hidden = false;
            LastError = "A janela selecionada foi fechada.";
        }
        return Target != null;
    }

    private void Reapply()
    {
        LastError = null;
        if (EnsureTarget())
        {
            var r = _windows.Apply(Target!.Handle, Percent, Hidden, _config.ClickThroughWhenHidden);
            if (!r.Ok) LastError = r.Error;
        }
        Changed?.Invoke();
    }
}
