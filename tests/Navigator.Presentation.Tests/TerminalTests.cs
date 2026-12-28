using Navigator.Core.Utilities;
using Navigator.Presentation.ViewModels;

namespace Navigator.Presentation.Tests;

public class TerminalTests
{
    [Theory]
    [InlineData(@"C:\Data\Foto", @"C:\Data\Foto")]
    [InlineData(PathHelper.ThisPc, @"C:\Data")] // da "Questo PC" si apre nella cartella dell'utente
    public async Task Terminal_opens_in_the_folder_of_the_active_tab(string path, string expected)
    {
        var shell = new RecordingShell();
        var vm = new MainViewModel(
            FakeFileSystem.Sample(),
            shell,
            new NoFileOperations(),
            new NoClipboard(),
            new SilentDialogs(),
            new MemoryStore(),
            new FakeWatcher(),
            new ImmediateDispatcher(),
            new FakeKnownFolders());
        await vm.InitializeAsync([@"C:\Data"]);
        await vm.SelectedTab!.NavigateToAsync(path);

        vm.OpenTerminalCommand.Execute(null);

        Assert.Equal(new[] { expected }, shell.Terminals);
    }
}
