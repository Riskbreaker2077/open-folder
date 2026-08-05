using System.Diagnostics;
using OpenFolder.App.Presentation;
using OpenFolder.Core.Files;
using OpenFolder.Core.Runtime;

namespace OpenFolder.IntegrationTests.Performance;

[TestClass]
public sealed class FolderUiBenchmarks
{
    [TestMethod]
    [TestCategory("Performance")]
    public async Task ThousandItemsLoadAndMemoryOnlyInteractionsMeetBudgets()
    {
        string root = Path.Combine(
            Path.GetTempPath(),
            "OpenFolder.FolderUiBenchmarks",
            Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        for (int index = 0; index < 1000; index++)
        {
            await File.WriteAllTextAsync(
                Path.Combine(root, $"material-{index:D4}.txt"),
                "contenido");
        }

        var viewModel = new MainViewModel(
            RuntimeSnapshot.NoPrivateNetwork(),
            new SharedFolderCatalog(root),
            new FileCopyService(root),
            new FileMutationService(root, new NoOpRecycleBin()));
        var load = Stopwatch.StartNew();
        await viewModel.RefreshAsync();
        load.Stop();
        Assert.HasCount(1000, viewModel.Items);
        Assert.IsLessThan(5000, load.Elapsed.TotalMilliseconds);

        RuntimeSnapshot sharing = RuntimeSnapshot.Sharing(
            new Uri("http://clase.local:8080/"),
            mdnsAddress: null,
            new Uri("http://192.168.1.20:8080/"),
            [],
            AliasStatus.Published);
        int withinBudget = 0;
        for (int index = 0; index < 100; index++)
        {
            var interaction = Stopwatch.StartNew();
            FileItem selected = viewModel.Items[index % viewModel.Items.Count];
            _ = selected.Name;
            _ = selected.Kind;
            viewModel.ApplySnapshot(sharing);
            _ = viewModel.CanStop;
            interaction.Stop();
            if (interaction.Elapsed < TimeSpan.FromMilliseconds(200))
            {
                withinBudget++;
            }
        }

        Assert.IsGreaterThanOrEqualTo(95, withinBudget);
        Directory.Delete(root, recursive: true);
    }

    private sealed class NoOpRecycleBin : IRecycleBin
    {
        public Task<bool> RecycleAsync(
            string path,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(true);
        }
    }
}
