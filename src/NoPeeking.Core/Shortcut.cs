namespace NoPeeking.Core;

[Flags]
public enum ShortcutModifiers : uint { None = 0, Alt = 1, Ctrl = 2, Shift = 4, Win = 8 }

/// <summary>Atalho global. Key é um código de tecla virtual (VK).</summary>
public sealed record Shortcut(ShortcutModifiers Modifiers, int Key)
{
    public string Display
    {
        get
        {
            var parts = new List<string>();
            if (Modifiers.HasFlag(ShortcutModifiers.Ctrl)) parts.Add("Ctrl");
            if (Modifiers.HasFlag(ShortcutModifiers.Alt)) parts.Add("Alt");
            if (Modifiers.HasFlag(ShortcutModifiers.Shift)) parts.Add("Shift");
            if (Modifiers.HasFlag(ShortcutModifiers.Win)) parts.Add("Win");
            parts.Add(KeyName(Key));
            return string.Join("+", parts);
        }
    }

    public static string KeyName(int vk) => vk switch
    {
        0x26 => "↑",
        0x28 => "↓",
        0x25 => "←",
        0x27 => "→",
        >= 0x30 and <= 0x39 or >= 0x41 and <= 0x5A => ((char)vk).ToString(),
        >= 0x70 and <= 0x87 => "F" + (vk - 0x6F),
        _ => $"0x{vk:X2}",
    };
}
