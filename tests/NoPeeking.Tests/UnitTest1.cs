using NoPeeking.Core;

namespace NoPeeking.Tests;

public class OpacityMathTests
{
    [Theory]
    [InlineData(50, 10, 60)]
    [InlineData(95, 10, 100)]
    [InlineData(15, -10, 10)]
    [InlineData(10, -10, 10)]
    public void Step_ClampsAndRounds(int start, int delta, int expected) =>
        Assert.Equal(expected, OpacityMath.Step(start, delta));

    [Fact]
    public void ToAlpha_Extremes()
    {
        Assert.Equal(255, OpacityMath.ToAlpha(100));
        Assert.Equal(26, OpacityMath.ToAlpha(10));
    }
}

public class StartupServiceTests
{
    [Fact]
    public void BuildCommand_QuotesPathAndAddsMinimized() =>
        Assert.Equal("\"C:\\Apps\\Meu App\\NoPeeking.exe\" --minimized",
            StartupService.BuildCommand(@"C:\Apps\Meu App\NoPeeking.exe"));

    [Theory]
    [InlineData(@"C:\Program Files\dotnet\dotnet.exe")]
    [InlineData("")]
    [InlineData(null)]
    public void BuildCommand_RejectsOtherExecutables(string? path) =>
        Assert.Null(StartupService.BuildCommand(path));
}

public class ConfigTests
{
    [Fact]
    public void RoundTrip_PreservesValues()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".json");
        try
        {
            new AppConfig { LastOpacity = 35 }.Save(path);
            var loaded = AppConfig.Load(path);
            Assert.Equal(35, loaded.LastOpacity);
            Assert.Equal("Ctrl+Alt+↑", loaded.Increase.Display);
            Assert.Equal("Ctrl+Alt+Q", loaded.Quit.Display);
        }
        finally { File.Delete(path); }
    }
}
