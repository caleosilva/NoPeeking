namespace NoPeeking.Core;

public static class OpacityMath
{
    public const int Min = 10;
    public const int Max = 100;

    public static int Clamp(int percent) => Math.Clamp(percent, Min, Max);

    /// <summary>Soma delta e arredonda para múltiplo de 5, dentro de 10–100.</summary>
    public static int Step(int percent, int delta)
    {
        int next = percent + delta;
        next = (int)Math.Round(next / 5.0) * 5;
        return Clamp(next);
    }

    public static byte ToAlpha(int percent) => (byte)Math.Round(Clamp(percent) * 255 / 100.0);
}
