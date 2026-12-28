using Navigator.Presentation.ViewModels;

namespace Navigator.Presentation.Tests;

public class FolderTreeSyncTests
{
    private static MainViewModel Create(FakeFileSystem? files = null) =>
        new(
            files ?? FakeFileSystem.Sample(),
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

    [Fact]
    public async Task A_selection_reported_late_by_the_view_is_not_taken_for_a_click()
    {
        var vm = Create();
        await vm.InitializeAsync([@"C:\Data"]);
        await vm.NavigateAsync(@"C:\Data\Foto");
        var node = vm.SelectedTreeNode;

        Assert.False(vm.IsSyncingTree);
        Assert.True(vm.IsTreeSelectionFromSync(node));
        Assert.False(vm.IsTreeSelectionFromSync(node)); // la seconda volta è un clic
    }

    [Fact]
    public async Task A_click_on_another_folder_of_the_tree_navigates()
    {
        var vm = Create();
        await vm.InitializeAsync([@"C:\Data"]);

        Assert.False(vm.IsTreeSelectionFromSync(vm.TreeRoots[0]));
        Assert.False(vm.IsTreeSelectionFromSync(null));
    }

    [Fact]
    public async Task A_folder_created_after_the_branch_was_loaded_is_added_to_the_tree()
    {
        var files = FakeFileSystem.Sample();
        var vm = Create(files);
        await vm.InitializeAsync([@"C:\Data\Foto"]);

        files.AddFolder(@"C:\Data", @"C:\Data\Archivio");
        await vm.NavigateAsync(@"C:\Data\Archivio");

        Assert.Equal(@"C:\Data\Archivio", vm.SelectedTreeNode?.FullPath);
    }
}
