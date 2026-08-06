using System.Collections.ObjectModel;
using System.IO;
using System.Windows.Media;
using OpenFolder.Core.Files;
using OpenFolder.Core.Networking;
using OpenFolder.Core.Runtime;
using OpenFolder.Core.Settings;

namespace OpenFolder.App.Presentation;

public sealed class MainViewModel : ObservableObject
{
    private readonly SharedFolderCatalog catalog;
    private readonly FileCopyService copyService;
    private readonly FileMutationService mutationService;
    private readonly Func<
        string,
        CancellationToken,
        Task<RuntimeSnapshot?>>? updateAlias;
    private RuntimeSnapshot snapshot;
    private string currentRelativeDirectory = "";
    private string errorMessage = "";
    private bool isCopying;
    private double copyProgress;
    private bool unexpectedRestartUsed;
    private string editableAlias;
    private string aliasFeedback = "";
    private ImageSource? qrCodeImage;

    public MainViewModel(
        RuntimeSnapshot initialSnapshot,
        SharedFolderCatalog catalog,
        FileCopyService copyService,
        FileMutationService mutationService,
        Func<
            string,
            CancellationToken,
            Task<RuntimeSnapshot?>>? updateAlias = null)
    {
        ArgumentNullException.ThrowIfNull(initialSnapshot);
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentNullException.ThrowIfNull(copyService);
        ArgumentNullException.ThrowIfNull(mutationService);
        if (!initialSnapshot.CanOpenMainWindow)
        {
            throw new ArgumentException(
                "The main window requires a usable initial snapshot.",
                nameof(initialSnapshot));
        }

        snapshot = initialSnapshot;
        this.catalog = catalog;
        this.copyService = copyService;
        this.mutationService = mutationService;
        this.updateAlias = updateAlias;
        editableAlias = initialSnapshot.AliasAddress?.Host
            .Split('.', StringSplitOptions.RemoveEmptyEntries)[0] ?? "clase";
        qrCodeImage = CreateQrCodeImage(initialSnapshot);
        AlternativeAddresses = new ObservableCollection<Uri>(
            initialSnapshot.AlternativeAddresses);
    }

    public ObservableCollection<FileItem> Items { get; } = [];

    public ObservableCollection<Uri> AlternativeAddresses { get; }

    public RuntimeSnapshot Snapshot => snapshot;

    public string StatusText => UiText.State(snapshot.State);

    public Uri? AliasAddress => snapshot.AliasAddress;

    public Uri? MdnsAddress => snapshot.MdnsAddress;

    public Uri? ComputerNameAddress => snapshot.ComputerNameAddress;

    public Uri? PrimaryIpAddress => snapshot.PrimaryIpAddress;

    public Uri? QrCodeAddress => ResolveQrCodeAddress(snapshot);

    public bool IsQrCodeVisible => QrCodeAddress is not null;

    public bool IsQrCodeUnavailable =>
        IsQrCodeVisible && qrCodeImage is null;

    public ImageSource? QrCodeImage => qrCodeImage;

    public bool IsAliasAvailable =>
        snapshot.AliasStatus == AliasStatus.Published;

    /// <summary>
    /// True while at least one address by name is usable, so the window can
    /// tell the teacher whether the local name works on this network.
    /// </summary>
    public bool IsHostAvailable =>
        snapshot.AliasAddress is not null || snapshot.MdnsAddress is not null;

    public bool CanSaveAlias => SettingsValidation.IsValidAlias(EditableAlias);

    public bool CanStop => snapshot.State == RuntimeState.Sharing;

    public bool CanStart =>
        snapshot.State is RuntimeState.Stopped or RuntimeState.NoPrivateNetwork ||
        (snapshot.State == RuntimeState.Error && !unexpectedRestartUsed);

    public string CurrentRelativeDirectory
    {
        get => currentRelativeDirectory;
        private set => SetProperty(ref currentRelativeDirectory, value);
    }

    public string ErrorMessage
    {
        get => errorMessage;
        private set => SetProperty(ref errorMessage, value);
    }

    public bool IsCopying
    {
        get => isCopying;
        private set => SetProperty(ref isCopying, value);
    }

    public double CopyProgress
    {
        get => copyProgress;
        private set => SetProperty(ref copyProgress, value);
    }

    /// <summary>
    /// The alias the teacher is editing. Upper case is folded to lower case
    /// instead of being rejected: mDNS host labels are case-insensitive, so
    /// "Clase" and "clase" name the same address and refusing one is noise.
    /// </summary>
    public string EditableAlias
    {
        get => editableAlias;
        set
        {
            if (SetProperty(ref editableAlias, NormalizeAlias(value)))
            {
                AliasFeedback = DescribeRejectedCharacters(editableAlias);
                Notify(nameof(CanSaveAlias));
            }
        }
    }

    /// <summary>
    /// Inline explanation shown next to the alias box. Empty while the value
    /// is acceptable.
    /// </summary>
    public string AliasFeedback
    {
        get => aliasFeedback;
        private set => SetProperty(ref aliasFeedback, value);
    }

    public static string NormalizeAlias(string? alias)
    {
        return alias is null ? "" : alias.Trim().ToLowerInvariant();
    }

    public async Task RefreshAsync(
        CancellationToken cancellationToken = default)
    {
        CatalogReadResult result = await catalog.ListAsync(
            CurrentRelativeDirectory,
            cancellationToken);
        if (!result.IsSuccess)
        {
            ErrorMessage = UiText.Error(result.ErrorCode);
            return;
        }

        Items.Clear();
        foreach (FileItem item in result.Items)
        {
            Items.Add(item);
        }

        ErrorMessage = "";
    }

    public async Task NavigateAsync(
        FileItem directory,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(directory);
        if (directory.Kind != FileItemKind.Directory)
        {
            return;
        }

        CurrentRelativeDirectory = directory.RelativePath;
        await RefreshAsync(cancellationToken);
    }

    public async Task NavigateUpAsync(
        CancellationToken cancellationToken = default)
    {
        CurrentRelativeDirectory =
            Path.GetDirectoryName(CurrentRelativeDirectory) ?? "";
        await RefreshAsync(cancellationToken);
    }

    public async Task CreateFolderAsync(
        string name,
        CancellationToken cancellationToken = default)
    {
        CreateDirectoryResult result = await catalog.CreateDirectoryAsync(
            CurrentRelativeDirectory,
            name,
            cancellationToken);
        ErrorMessage = result.IsCreated ? "" : UiText.Error(result.ErrorCode);
        if (result.IsCreated)
        {
            await RefreshAsync(cancellationToken);
        }
    }

    public async Task RenameAsync(
        FileItem item,
        string newName,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(item);
        FileMutationResult result = await mutationService.RenameAsync(
            item.RelativePath,
            newName,
            cancellationToken);
        ErrorMessage = result.IsSuccess ? "" : UiText.Error(result.ErrorCode);
        if (result.IsSuccess)
        {
            await RefreshAsync(cancellationToken);
        }
    }

    public async Task DeleteAsync(
        FileItem item,
        bool confirmed,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(item);
        FileMutationResult result = await mutationService.DeleteAsync(
            item.RelativePath,
            confirmed,
            cancellationToken);
        ErrorMessage = result.IsSuccess ? "" : UiText.Error(result.ErrorCode);
        if (result.IsSuccess)
        {
            await RefreshAsync(cancellationToken);
        }
    }

    public async Task CopyAsync(
        string source,
        CopyConflictPolicy conflictPolicy,
        CancellationToken cancellationToken = default)
    {
        IsCopying = true;
        CopyProgress = 0;
        var progress = new Progress<CopyProgress>(value =>
        {
            CopyProgress = value.TotalBytes == 0
                ? 0
                : Math.Clamp(
                    (double)value.BytesCopied / value.TotalBytes,
                    0,
                    1);
        });
        try
        {
            CopyResult result = await copyService.CopyAsync(
                source,
                CurrentRelativeDirectory,
                conflictPolicy,
                progress,
                cancellationToken);
            ErrorMessage = result.IsSuccess ? "" : UiText.Error(result.ErrorCode);
            await RefreshAsync(CancellationToken.None);
        }
        finally
        {
            IsCopying = false;
        }
    }

    public bool TryBeginManualRestart()
    {
        if (!CanStart)
        {
            return false;
        }

        if (snapshot.State == RuntimeState.Error)
        {
            unexpectedRestartUsed = true;
        }

        return true;
    }

    public async Task<bool> SaveAliasAsync(
        CancellationToken cancellationToken = default)
    {
        if (!SettingsValidation.IsValidAlias(EditableAlias))
        {
            AliasFeedback = DescribeRejectedCharacters(EditableAlias) is
                { Length: > 0 } rejected
                    ? rejected
                    : "Usa de 1 a 63 letras, números o guiones; sin guion al " +
                        "inicio ni al final.";
            return false;
        }

        if (updateAlias is null)
        {
            AliasFeedback = "No se pudo actualizar el alias en este momento.";
            return false;
        }

        RuntimeSnapshot? updated = await updateAlias(
            EditableAlias,
            cancellationToken);
        if (updated is null)
        {
            AliasFeedback = "No se pudo publicar el nuevo alias.";
            return false;
        }

        AliasFeedback = "";
        ApplySnapshot(updated);
        return true;
    }

    /// <summary>
    /// Names the characters the teacher typed that a host label cannot carry,
    /// so the warning points at the offending key instead of restating the
    /// whole rule.
    /// </summary>
    public static string DescribeRejectedCharacters(string? alias)
    {
        if (string.IsNullOrEmpty(alias))
        {
            return "";
        }

        if (alias.Length > 63)
        {
            return "El alias no puede pasar de 63 caracteres.";
        }

        char[] rejected = alias
            .Where(character => !IsAllowedAliasCharacter(character))
            .Distinct()
            .Take(4)
            .ToArray();
        if (rejected.Length == 0)
        {
            return "";
        }

        string listed = string.Join(
            " ",
            rejected.Select(character =>
                character == ' ' ? "espacio" : $"«{character}»"));
        return $"No se admite {listed}. Usa solo letras sin tilde, números " +
            "y guiones.";
    }

    private static bool IsAllowedAliasCharacter(char character)
    {
        return char.IsAsciiLetterLower(character) ||
            char.IsAsciiDigit(character) ||
            character == '-';
    }

    public void ApplySnapshot(RuntimeSnapshot next)
    {
        ArgumentNullException.ThrowIfNull(next);
        snapshot = next;
        qrCodeImage = CreateQrCodeImage(next);
        AlternativeAddresses.Clear();
        foreach (Uri address in next.AlternativeAddresses)
        {
            AlternativeAddresses.Add(address);
        }

        ErrorMessage = UiText.Error(next.LastFailure);
        Notify(nameof(Snapshot));
        Notify(nameof(StatusText));
        Notify(nameof(AliasAddress));
        Notify(nameof(ComputerNameAddress));
        Notify(nameof(PrimaryIpAddress));
        Notify(nameof(QrCodeAddress));
        Notify(nameof(IsQrCodeVisible));
        Notify(nameof(QrCodeImage));
        Notify(nameof(IsQrCodeUnavailable));
        Notify(nameof(IsAliasAvailable));
        Notify(nameof(CanStop));
        Notify(nameof(CanStart));
    }

    private static Uri? ResolveQrCodeAddress(RuntimeSnapshot snapshot)
    {
        return snapshot.State == RuntimeState.Sharing
            ? snapshot.PrimaryIpAddress
            : null;
    }

    private static ImageSource? CreateQrCodeImage(RuntimeSnapshot snapshot)
    {
        Uri? address = ResolveQrCodeAddress(snapshot);
        if (address is null)
        {
            return null;
        }

        try
        {
            QrModuleMatrix matrix = QrModuleMatrix.FromAddress(address);
            return QrCodeImageFactory.Create(matrix);
        }
        catch
        {
            return null;
        }
    }
}
