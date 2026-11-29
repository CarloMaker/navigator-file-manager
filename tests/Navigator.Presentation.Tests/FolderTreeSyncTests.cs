using Navigator.Presentation.ViewModels;

namespace Navigator.Presentation.Tests;

public class FolderTreeSyncTests
{
    private static MainViewModel Create() =>
        new(
            FakeFileSystem.Sample(),
            new RecordingShell(),
            new NoFileOperations(),
            new NoClipboard(),
            new SilentDialogs(),
            new MemoryStore(),
            new FakeWatcher(),
            new ImmediateDispatcher(),
            new FakeKnownFolders());

    [Fact]
    public async Task With_sync_on_the_tree_selects_the_open_folder()
    {
        var vm = Create();
        await vm.InitializeAsync([@"C:\Data"]);
        Assert.True(vm.SyncFolderTree);

        await vm.NavigateAsync(@"C:\Data\Foto");

        Assert.Equal(@"C:\Data\Foto", vm.SelectedTreeNode?.FullPath);
    }

    [Fact]
    public async Task With_sync_off_the_tree_does_not_follow_and_drops_a_stale_selection()
    {
        var vm = Create();
        await vm.InitializeAsync([@"C:\Data"]);
        Assert.Equal(@"C:\Data", vm.SelectedTreeNode?.FullPath);

        vm.SyncFolderTree = false;
        await vm.NavigateAsync(@"C:\Data\Foto");

        Assert.Null(vm.SelectedTreeNode);
    }

    [Fact]
    public async Task Turning_sync_back_on_selects_the_open_folder()
    {
        var vm = Create();
        await vm.InitializeAsync([@"C:\Data"]);
        vm.SyncFolderTree = false;
        await vm.NavigateAsync(@"C:\Data\Foto");

        vm.SyncFolderTree = true;

        Assert.Equal(@"C:\Data\Foto", vm.SelectedTreeNode?.FullPath);
    }
}
