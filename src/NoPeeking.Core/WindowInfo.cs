namespace NoPeeking.Core;

public sealed record WindowInfo(IntPtr Handle, string Title, string ProcessName, string? ExePath = null);
