using System.Collections.ObjectModel;

namespace OpenFolder.Core.Runtime;

public enum RuntimeState
{
    Starting,
    Sharing,
    Stopped,
    Error,
    NoPrivateNetwork,
}

public enum AliasStatus
{
    Published,
    Unavailable,
    NotApplicable,
}

public sealed class RuntimeSnapshot
{
    private RuntimeSnapshot(
        RuntimeState state,
        Uri? aliasAddress,
        Uri? mdnsAddress,
        Uri? primaryIpAddress,
        IReadOnlyList<Uri> alternativeAddresses,
        AliasStatus aliasStatus,
        Uri? computerNameAddress,
        string? lastFailure)
    {
        State = state;
        AliasAddress = aliasAddress;
        MdnsAddress = mdnsAddress;
        PrimaryIpAddress = primaryIpAddress;
        AlternativeAddresses = alternativeAddresses;
        AliasStatus = aliasStatus;
        ComputerNameAddress = computerNameAddress;
        LastFailure = lastFailure;
    }

    public RuntimeState State { get; }

    public Uri? MdnsAddress { get; }

    public Uri? AliasAddress { get; }

    public Uri? PrimaryIpAddress { get; }

    public Uri? ComputerNameAddress { get; }

    public IReadOnlyList<Uri> AlternativeAddresses { get; }

    public AliasStatus AliasStatus { get; }

    public string? LastFailure { get; }

    public bool CanOpenMainWindow =>
        State is RuntimeState.Sharing or RuntimeState.NoPrivateNetwork;

    public static RuntimeSnapshot Starting()
    {
        return Empty(RuntimeState.Starting);
    }

    public static RuntimeSnapshot Sharing(
        Uri? aliasAddress,
        Uri? mdnsAddress,
        Uri primaryIpAddress,
        IEnumerable<Uri>? alternativeAddresses,
        AliasStatus aliasStatus,
        Uri? computerNameAddress = null)
    {
        ArgumentNullException.ThrowIfNull(primaryIpAddress);
        EnsureHttpAddress(primaryIpAddress, nameof(primaryIpAddress));

        // The alias address exists exactly while the own responder can serve
        // it; the DNS-SD address is independent of that.
        if (aliasStatus == AliasStatus.Published)
        {
            ArgumentNullException.ThrowIfNull(aliasAddress);
        }
        else if (aliasAddress is not null)
        {
            throw new ArgumentException(
                "An alias address requires Published alias status.",
                nameof(aliasAddress));
        }

        if (aliasAddress is not null)
        {
            EnsureHttpAddress(aliasAddress, nameof(aliasAddress));
        }

        if (mdnsAddress is not null)
        {
            EnsureHttpAddress(mdnsAddress, nameof(mdnsAddress));
        }

        if (computerNameAddress is not null)
        {
            EnsureHttpAddress(
                computerNameAddress,
                nameof(computerNameAddress));
        }

        Uri[] alternatives = alternativeAddresses?.ToArray() ?? [];
        foreach (Uri address in alternatives)
        {
            ArgumentNullException.ThrowIfNull(address);
            EnsureHttpAddress(address, nameof(alternativeAddresses));
        }

        if (aliasStatus == AliasStatus.NotApplicable)
        {
            throw new ArgumentException(
                "Sharing requires a published or unavailable alias status.",
                nameof(aliasStatus));
        }

        return new RuntimeSnapshot(
            RuntimeState.Sharing,
            aliasAddress,
            mdnsAddress,
            primaryIpAddress,
            new ReadOnlyCollection<Uri>(alternatives),
            aliasStatus,
            computerNameAddress,
            lastFailure: null);
    }

    public static RuntimeSnapshot Stopped()
    {
        return Empty(RuntimeState.Stopped);
    }

    public static RuntimeSnapshot NoPrivateNetwork()
    {
        return Empty(RuntimeState.NoPrivateNetwork);
    }

    public static RuntimeSnapshot Error(string failureCode)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(failureCode);
        return new RuntimeSnapshot(
            RuntimeState.Error,
            aliasAddress: null,
            mdnsAddress: null,
            primaryIpAddress: null,
            Array.Empty<Uri>(),
            AliasStatus.NotApplicable,
            computerNameAddress: null,
            failureCode);
    }

    private static RuntimeSnapshot Empty(RuntimeState state)
    {
        return new RuntimeSnapshot(
            state,
            aliasAddress: null,
            mdnsAddress: null,
            primaryIpAddress: null,
            Array.Empty<Uri>(),
            AliasStatus.NotApplicable,
            computerNameAddress: null,
            lastFailure: null);
    }

    private static void EnsureHttpAddress(Uri address, string parameterName)
    {
        if (!address.IsAbsoluteUri ||
            !string.Equals(address.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException(
                "Runtime addresses must be absolute HTTP URIs.",
                parameterName);
        }
    }
}
