using OpenFolder.App.Presentation;
using OpenFolder.Core.Engine;
using OpenFolder.Core.Files;
using OpenFolder.Core.Networking;
using OpenFolder.Core.Runtime;

namespace OpenFolder.Core.Tests.Presentation;

[TestClass]
public sealed class MainViewModelTests
{
    private string testRoot = null!;

    [TestInitialize]
    public void Initialize()
    {
        testRoot = Path.Combine(
            Path.GetTempPath(),
            "OpenFolder.ViewModelTests",
            Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(testRoot);
    }

    [TestCleanup]
    public void Cleanup()
    {
        Directory.Delete(testRoot, recursive: true);
    }

    [TestMethod]
    public async Task RefreshProjectsFolderFirstAndNavigatesWithoutLeavingRoot()
    {
        Directory.CreateDirectory(Path.Combine(testRoot, "Material"));
        await File.WriteAllTextAsync(Path.Combine(testRoot, "guia.pdf"), "content");
        MainViewModel viewModel = CreateViewModel(SharingSnapshot());

        await viewModel.RefreshAsync();

        Assert.HasCount(2, viewModel.Items);
        Assert.AreEqual(FileItemKind.Directory, viewModel.Items[0].Kind);
        await viewModel.NavigateAsync(viewModel.Items[0]);
        Assert.AreEqual("Material", viewModel.CurrentRelativeDirectory);
        await viewModel.NavigateUpAsync();
        Assert.AreEqual("", viewModel.CurrentRelativeDirectory);
    }

    [TestMethod]
    public void SharingSnapshotExposesMdnsAndComputerNameAddresses()
    {
        MainViewModel viewModel = CreateViewModel(SharingSnapshot());

        Assert.AreEqual("Compartiendo", viewModel.StatusText);
        Assert.AreEqual(
            "http://aula-docente.local:8080/",
            viewModel.MdnsAddress!.AbsoluteUri);
        Assert.AreEqual(
            "http://aula-docente:8080/",
            viewModel.ComputerNameAddress!.AbsoluteUri);
        Assert.AreEqual("http://192.168.1.20:8080/", viewModel.PrimaryIpAddress!.AbsoluteUri);
        Assert.HasCount(1, viewModel.AlternativeAddresses);
        Assert.AreEqual(
            "http://clase.local:8080/",
            viewModel.AliasAddress!.AbsoluteUri);
        Assert.IsTrue(viewModel.IsHostAvailable);
        Assert.IsTrue(viewModel.CanStop);
    }

    [TestMethod]
    public void SharingWithoutResponderHidesTheAliasAddress()
    {
        MainViewModel viewModel = CreateViewModel(RuntimeSnapshot.Sharing(
            aliasAddress: null,
            mdnsAddress: null,
            primaryIpAddress: new Uri("http://192.168.1.20:8080/"),
            alternativeAddresses: null,
            AliasStatus.Unavailable));

        Assert.IsNull(viewModel.AliasAddress);
        Assert.IsFalse(viewModel.IsHostAvailable);
        Assert.AreEqual(
            "http://192.168.1.20:8080/",
            viewModel.PrimaryIpAddress!.AbsoluteUri);
    }

    [TestMethod]
    public void AliasEditorKeepsThePreviousValueWhenTheNewOneIsInvalid()
    {
        MainViewModel viewModel = CreateViewModel(SharingSnapshot());
        viewModel.EditableAlias = "clase";

        viewModel.EditableAlias = "NO VALIDO";

        Assert.IsFalse(viewModel.CanSaveAlias);
    }

    [TestMethod]
    public void AliasEditorFoldsUpperCaseInsteadOfRejectingIt()
    {
        MainViewModel viewModel = CreateViewModel(SharingSnapshot());

        viewModel.EditableAlias = "Clase10A";

        Assert.AreEqual("clase10a", viewModel.EditableAlias);
        Assert.IsTrue(viewModel.CanSaveAlias);
        Assert.AreEqual("", viewModel.AliasFeedback);
    }

    [TestMethod]
    public void AliasEditorNamesTheRejectedCharacter()
    {
        MainViewModel viewModel = CreateViewModel(SharingSnapshot());

        viewModel.EditableAlias = "clase#10";

        Assert.IsFalse(viewModel.CanSaveAlias);
        StringAssert.Contains(viewModel.AliasFeedback, "«#»");
    }

    [TestMethod]
    public void AliasEditorReportsSpacesByName()
    {
        Assert.IsTrue(
            MainViewModel
                .DescribeRejectedCharacters("mi clase")
                .Contains("espacio", StringComparison.Ordinal));
    }

    [TestMethod]
    public void AliasEditorTrimsAndFoldsBeforeValidating()
    {
        Assert.AreEqual("sala-2", MainViewModel.NormalizeAlias("  SALA-2 "));
        Assert.AreEqual("", MainViewModel.DescribeRejectedCharacters("sala-2"));
    }

    [TestMethod]
    public void NoCompatibleNetworkShowsGuidanceWithoutAddresses()
    {
        MainViewModel viewModel = CreateViewModel(
            RuntimeSnapshot.NoPrivateNetwork());

        Assert.AreEqual("Sin red local compatible", viewModel.StatusText);
        Assert.IsNull(viewModel.MdnsAddress);
        Assert.IsNull(viewModel.ComputerNameAddress);
        Assert.IsNull(viewModel.PrimaryIpAddress);
        Assert.IsNull(viewModel.AliasAddress);
        Assert.IsTrue(viewModel.CanStart);
    }

    [STATestMethod]
    public void SharingSnapshotExposesQrCodeForPrimaryAddress()
    {
        MainViewModel viewModel = CreateViewModel(SharingSnapshot());

        Assert.IsTrue(viewModel.IsQrCodeVisible);
        Assert.AreEqual(viewModel.PrimaryIpAddress, viewModel.QrCodeAddress);
        Assert.IsNotNull(viewModel.QrCodeImage);
    }

    [STATestMethod]
    public void NoCompatibleNetworkHidesQrCode()
    {
        MainViewModel viewModel = CreateViewModel(
            RuntimeSnapshot.NoPrivateNetwork());

        Assert.IsFalse(viewModel.IsQrCodeVisible);
        Assert.IsNull(viewModel.QrCodeAddress);
        Assert.IsNull(viewModel.QrCodeImage);
    }

    [STATestMethod]
    public void StoppedAndErrorHideQrCodeAfterSharing()
    {
        MainViewModel viewModel = CreateViewModel(SharingSnapshot());

        viewModel.ApplySnapshot(RuntimeSnapshot.Stopped());
        Assert.IsFalse(viewModel.IsQrCodeVisible);
        Assert.IsNull(viewModel.QrCodeImage);

        viewModel.ApplySnapshot(RuntimeSnapshot.Error(EngineFailureCode.Exited));
        Assert.IsFalse(viewModel.IsQrCodeVisible);
        Assert.IsNull(viewModel.QrCodeImage);
    }

    [STATestMethod]
    public void QrCodeAddressUpdatesWhenPrimaryAddressChanges()
    {
        MainViewModel viewModel = CreateViewModel(SharingSnapshot());
        Uri firstAddress = viewModel.QrCodeAddress!;

        RuntimeSnapshot changed = RuntimeSnapshot.Sharing(
            aliasAddress: new Uri("http://clase.local:8080/"),
            mdnsAddress: new Uri("http://aula-docente.local:8080/"),
            primaryIpAddress: new Uri("http://10.0.0.99:8080/"),
            alternativeAddresses: [],
            aliasStatus: AliasStatus.Published,
            computerNameAddress: new Uri("http://aula-docente:8080/"));
        viewModel.ApplySnapshot(changed);

        Assert.AreNotEqual(firstAddress, viewModel.QrCodeAddress);
        Assert.AreEqual(new Uri("http://10.0.0.99:8080/"), viewModel.QrCodeAddress);
        Assert.IsNotNull(viewModel.QrCodeImage);
    }

    [STATestMethod]
    public void SharingSnapshotWithEncodableAddressLeavesQrCodeUnavailableFalse()
    {
        MainViewModel viewModel = CreateViewModel(SharingSnapshot());

        Assert.IsTrue(viewModel.IsQrCodeVisible);
        Assert.IsNotNull(viewModel.QrCodeImage);
        Assert.IsFalse(viewModel.IsQrCodeUnavailable);
    }

    [STATestMethod]
    public void SharingSnapshotWithUnencodableAddressMarksQrCodeUnavailable()
    {
        Uri longAddress = new("http://192.168.1.20:8080/" + new string('a', 8000));
        RuntimeSnapshot snapshot = RuntimeSnapshot.Sharing(
            aliasAddress: null,
            mdnsAddress: null,
            primaryIpAddress: longAddress,
            alternativeAddresses: null,
            AliasStatus.Unavailable);

        MainViewModel viewModel = CreateViewModel(snapshot);

        Assert.IsTrue(viewModel.IsQrCodeVisible);
        Assert.IsNull(viewModel.QrCodeImage);
        Assert.IsTrue(viewModel.IsQrCodeUnavailable);
    }

    [STATestMethod]
    public void StoppedSnapshotDoesNotExposeQrCodeUnavailable()
    {
        MainViewModel viewModel = CreateViewModel(SharingSnapshot());

        viewModel.ApplySnapshot(RuntimeSnapshot.Stopped());

        Assert.IsFalse(viewModel.IsQrCodeVisible);
        Assert.IsNull(viewModel.QrCodeImage);
        Assert.IsFalse(viewModel.IsQrCodeUnavailable);
    }

    [TestMethod]
    public void UnexpectedExitAllowsOnlyOneManualRestart()
    {
        MainViewModel viewModel = CreateViewModel(SharingSnapshot());
        viewModel.ApplySnapshot(RuntimeSnapshot.Error(EngineFailureCode.Exited));

        Assert.IsTrue(viewModel.CanStart);
        Assert.IsTrue(viewModel.TryBeginManualRestart());
        Assert.IsFalse(viewModel.CanStart);
        Assert.IsFalse(viewModel.TryBeginManualRestart());
        StringAssert.Contains(viewModel.ErrorMessage, "inesperadamente");
    }

    [TestMethod]
    public async Task MutationsRefreshVisibleItemsAndNeverDeleteWithoutConfirmation()
    {
        await File.WriteAllTextAsync(Path.Combine(testRoot, "guia.txt"), "content");
        var recycle = new RecordingRecycleBin();
        MainViewModel viewModel = CreateViewModel(SharingSnapshot(), recycle);
        await viewModel.RefreshAsync();

        await viewModel.DeleteAsync(viewModel.Items[0], confirmed: false);

        Assert.IsFalse(recycle.WasCalled);
        Assert.HasCount(1, viewModel.Items);
        StringAssert.Contains(viewModel.ErrorMessage, "cancelada");
    }

    private MainViewModel CreateViewModel(
        RuntimeSnapshot snapshot,
        IRecycleBin? recycleBin = null)
    {
        return new MainViewModel(
            snapshot,
            new SharedFolderCatalog(testRoot),
            new FileCopyService(testRoot),
            new FileMutationService(
                testRoot,
                recycleBin ?? new RecordingRecycleBin()));
    }

    private static RuntimeSnapshot SharingSnapshot()
    {
        return RuntimeSnapshot.Sharing(
            new Uri("http://clase.local:8080/"),
            new Uri("http://aula-docente.local:8080/"),
            new Uri("http://192.168.1.20:8080/"),
            [new Uri("http://10.0.0.20:8080/")],
            AliasStatus.Published,
            new Uri("http://aula-docente:8080/"));
    }

    private sealed class RecordingRecycleBin : IRecycleBin
    {
        public bool WasCalled { get; private set; }

        public Task<bool> RecycleAsync(
            string path,
            CancellationToken cancellationToken = default)
        {
            WasCalled = true;
            return Task.FromResult(true);
        }
    }
}
