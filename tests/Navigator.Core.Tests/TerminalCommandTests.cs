using Navigator.Core.Utilities;

namespace Navigator.Core.Tests;

public class TerminalCommandTests
{
    [Theory]
    [InlineData(@"C:\Users\Anna", @"C:\Users\Anna")]
    [InlineData(@"C:", @"C:\")]
    [InlineData(@"C:\Con spazi & simboli", @"C:\Con spazi & simboli")]
    [InlineData(@"\\server\dati\a", @"\\server\dati\a")]
    [InlineData(@"C:\a;b", @"C:\a\;b")]
    public void Windows_Terminal_receives_the_folder(string folder, string expected)
    {
        var first = TerminalCommand.GetCandidates(folder)[0];

        Assert.Equal("wt.exe", first.FileName);
        Assert.Equal(new[] { "-d", expected }, first.Arguments);
    }

    [Fact]
    public void Falls_back_to_PowerShell_and_then_to_the_command_prompt() =>
        Assert.Equal(
            new[] { "wt.exe", "powershell.exe", "cmd.exe" },
            TerminalCommand.GetCandidates(@"C:\").Select(c => c.FileName).ToArray());
}
