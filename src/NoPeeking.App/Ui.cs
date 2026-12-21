using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using NoPeeking.Core;

namespace NoPeeking.App;

internal static class Ui
{
    private static readonly string[] AppColors = { "#9DB4FF", "#8FD9B6", "#F0C27A", "#E5A3D4" };

    public static Brush ColorFor(string key)
    {
        int h = 0;
        foreach (char c in key.ToLowerInvariant()) h = unchecked(h * 31 + c);
        var color = (Color)ColorConverter.ConvertFromString(AppColors[(h & 0x7FFFFFFF) % AppColors.Length]);
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }

    private static readonly System.Collections.Generic.Dictionary<string, System.Windows.Media.ImageSource?> IconCache =
        new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Ícone do executável (em cache). Null se não for possível obter.</summary>
    public static System.Windows.Media.ImageSource? IconFor(string? exePath)
    {
        if (string.IsNullOrEmpty(exePath)) return null;
        if (IconCache.TryGetValue(exePath, out var cached)) return cached;

        System.Windows.Media.ImageSource? image = null;
        try
        {
            using var icon = System.Drawing.Icon.ExtractAssociatedIcon(exePath);
            if (icon != null)
            {
                var src = System.Windows.Interop.Imaging.CreateBitmapSourceFromHIcon(
                    icon.Handle, Int32Rect.Empty, System.Windows.Media.Imaging.BitmapSizeOptions.FromEmptyOptions());
                src.Freeze();
                image = src;
            }
        }
        catch { /* sem ícone: usa a inicial colorida */ }
        IconCache[exePath] = image;
        return image;
    }

    /// <summary>Quadradinho do app: ícone real quando houver, senão a inicial sobre cor decorativa.</summary>
    public static void FillTile(Border tile, WindowInfo? info, double iconSize)
    {
        var icon = IconFor(info?.ExePath);
        if (info != null && icon != null)
        {
            tile.Background = new SolidColorBrush(Color.FromArgb(0x26, 0xFF, 0xFF, 0xFF));
            tile.Child = new Image
            {
                Source = icon, Width = iconSize, Height = iconSize,
                HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
            };
            RenderOptions.SetBitmapScalingMode(tile.Child, BitmapScalingMode.HighQuality);
            return;
        }

        tile.Background = info == null ? new SolidColorBrush(Color.FromRgb(0x3A, 0x3A, 0x3A)) : ColorFor(info.ProcessName);
        tile.Child = new TextBlock
        {
            Text = info == null ? "?" : Initial(info.ProcessName),
            FontWeight = FontWeights.SemiBold,
            Foreground = new SolidColorBrush(Color.FromRgb(0x10, 0x13, 0x1C)),
            HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
        };
    }

    public static string Initial(string name) =>
        string.IsNullOrWhiteSpace(name) ? "?" : name.Trim()[0].ToString().ToUpperInvariant();

    /// <summary>Teclas do atalho como "kbd" (fundo #3a3a3a, borda #4d4d4d com base de 2px).</summary>
    public static StackPanel Kbd(Shortcut shortcut)
    {
        var panel = new StackPanel { Orientation = Orientation.Horizontal };
        string[] keys = shortcut.Display.Split('+');
        for (int i = 0; i < keys.Length; i++)
        {
            panel.Children.Add(new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(0x3A, 0x3A, 0x3A)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(0x4D, 0x4D, 0x4D)),
                BorderThickness = new Thickness(1, 1, 1, 2),
                CornerRadius = new CornerRadius(5),
                MinWidth = 24,
                Padding = new Thickness(7, 2, 7, 2),
                Margin = new Thickness(i == 0 ? 0 : 4, 0, 0, 0),
                Child = new TextBlock
                {
                    Text = keys[i],
                    FontSize = 12,
                    Foreground = new SolidColorBrush(Color.FromRgb(0xF3, 0xF3, 0xF3)),
                    HorizontalAlignment = HorizontalAlignment.Center,
                },
            });
        }
        return panel;
    }

    /// <summary>Ícone da bandeja desenhado em tempo de execução (olho cortado).</summary>
    public static System.Drawing.Icon CreateTrayIcon()
    {
        using var bmp = new System.Drawing.Bitmap(32, 32);
        using (var g = System.Drawing.Graphics.FromImage(bmp))
        {
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            var accent = System.Drawing.Color.FromArgb(0x9D, 0xB4, 0xFF);
            using var pen = new System.Drawing.Pen(accent, 3f);
            g.DrawEllipse(pen, 3, 9, 26, 14);
            using var fill = new System.Drawing.SolidBrush(accent);
            g.FillEllipse(fill, 12, 12, 8, 8);
            using var slash = new System.Drawing.Pen(System.Drawing.Color.White, 3f);
            g.DrawLine(slash, 5, 27, 27, 5);
        }
        IntPtr h = bmp.GetHicon();
        return (System.Drawing.Icon)System.Drawing.Icon.FromHandle(h).Clone();
    }
}
