using System.Windows;
using OpenFolder.App.Presentation;
using OpenFolder.Core.Files;
using OpenFolder.Core.Runtime;

namespace OpenFolder.IntegrationTests.App;

[TestClass]
public sealed class MainWindowTests
{
    [STATestMethod]
    public void WindowIsFolderLikeDropTargetBoundToUsableViewModel()
    {
        string root = CreateTestRoot();
        try
        {
            MainViewModel viewModel = CreateViewModel(root);
            var window = new MainWindow(viewModel);

            Assert.AreSame(viewModel, window.DataContext);
            Assert.AreEqual("Open Folder", window.Title);
            Assert.IsTrue(window.AllowDrop);
            Assert.IsGreaterThanOrEqualTo(820, window.MinWidth);
            window.Close();
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [STATestMethod]
    public void WindowCanBeShownWithPublishedAddresses()
    {
        string root = CreateTestRoot();
        try
        {
            RuntimeSnapshot sharing = RuntimeSnapshot.Sharing(
                new Uri("http://clase.local:8080/"),
                new Uri("http://aula-docente.local:8080/"),
                new Uri("http://192.168.1.20:8080/"),
                [],
                AliasStatus.Published,
                new Uri("http://aula-docente:8080/"));
            var viewModel = new MainViewModel(
                sharing,
                new SharedFolderCatalog(root),
                new FileCopyService(root),
                new FileMutationService(root, new NoOpRecycleBin()));
            var window = new MainWindow(viewModel);

            window.Show();

            Assert.IsTrue(window.IsVisible);
            Assert.IsNull(
                window.FindName("ComputerNameAddressBox"),
                "El bloque 'Nombre del equipo (alternativa)' ya no se renderiza; " +
                "la dirección basada en el nombre del equipo queda en el snapshot " +
                "pero no se ofrece como alternativa visible al profesor.");
            window.Close();
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [STATestMethod]
    public void ExtractDroppedPathsAcceptsExistingFilesAndDirectoriesOnly()
    {
        string root = CreateTestRoot();
        string file = Path.Combine(root, "guia.txt");
        File.WriteAllText(file, "content");
        var data = new DataObject();
        data.SetData(
            DataFormats.FileDrop,
            new[] { file, root, Path.Combine(root, "missing.txt") });

        string[] result = MainWindow.ExtractDroppedPaths(data);

        CollectionAssert.AreEqual(new[] { file, root }, result);
        Directory.Delete(root, recursive: true);
    }

    [STATestMethod]
    public void HasNameConflictDetectsExistingNameCaseInsensitively()
    {
        string[] existing = ["Guia.txt", "Tareas"];

        Assert.IsTrue(MainWindow.HasNameConflict(existing, "guia.txt"));
        Assert.IsFalse(MainWindow.HasNameConflict(existing, "nuevo.txt"));
    }

    [STATestMethod]
    public void FatalSnapshotCannotConstructMainViewModelOrWindow()
    {
        string root = CreateTestRoot();
        try
        {
            Assert.ThrowsExactly<ArgumentException>(() =>
                new MainViewModel(
                    RuntimeSnapshot.Error("Engine.Missing"),
                    new SharedFolderCatalog(root),
                    new FileCopyService(root),
                    new FileMutationService(root, new NoOpRecycleBin())));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    private static MainViewModel CreateViewModel(string root)
    {
        return new MainViewModel(
            RuntimeSnapshot.NoPrivateNetwork(),
            new SharedFolderCatalog(root),
            new FileCopyService(root),
            new FileMutationService(root, new NoOpRecycleBin()));
    }

    private static string CreateTestRoot()
    {
        string root = Path.Combine(
            Path.GetTempPath(),
            "OpenFolder.MainWindowTests",
            Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        return root;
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
