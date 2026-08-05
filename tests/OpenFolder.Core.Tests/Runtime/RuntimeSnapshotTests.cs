using OpenFolder.Core.Runtime;

namespace OpenFolder.Core.Tests.Runtime;

[TestClass]
public sealed class RuntimeSnapshotTests
{
    [TestMethod]
    public void SharingSnapshotExposesOnlySafeAddresses()
    {
        var alias = new Uri("http://clase.local:8080/");
        var mdns = new Uri("http://aula-docente.local:8080/");
        var computerName = new Uri("http://aula-docente:8080/");
        var primary = new Uri("http://192.168.1.20:8080/");
        var alternative = new Uri("http://10.0.0.20:8080/");

        RuntimeSnapshot snapshot = RuntimeSnapshot.Sharing(
            alias,
            mdns,
            primary,
            [alternative],
            AliasStatus.Published,
            computerName);

        Assert.AreEqual(RuntimeState.Sharing, snapshot.State);
        Assert.AreEqual(alias, snapshot.AliasAddress);
        Assert.AreEqual(mdns, snapshot.MdnsAddress);
        Assert.AreEqual(computerName, snapshot.ComputerNameAddress);
        Assert.AreEqual(primary, snapshot.PrimaryIpAddress);
        Assert.HasCount(1, snapshot.AlternativeAddresses);
        Assert.AreEqual(alternative, snapshot.AlternativeAddresses[0]);
        Assert.IsNull(snapshot.LastFailure);
        Assert.IsTrue(snapshot.CanOpenMainWindow);
    }

    [TestMethod]
    public void SharingSnapshotRejectsAliasStatusPublishedWithoutAliasAddress()
    {
        Assert.ThrowsExactly<ArgumentNullException>(
            () => RuntimeSnapshot.Sharing(
                aliasAddress: null,
                mdnsAddress: null,
                primaryIpAddress: new Uri("http://192.168.1.20:8080/"),
                alternativeAddresses: null,
                AliasStatus.Published));
    }

    [TestMethod]
    public void SharingSnapshotRejectsAliasAddressWhenTheResponderIsUnavailable()
    {
        Assert.ThrowsExactly<ArgumentException>(
            () => RuntimeSnapshot.Sharing(
                aliasAddress: new Uri("http://clase.local:8080/"),
                mdnsAddress: null,
                primaryIpAddress: new Uri("http://192.168.1.20:8080/"),
                alternativeAddresses: null,
                AliasStatus.Unavailable));
    }

    [TestMethod]
    public void SharingSnapshotKeepsMdnsAddressIndependentFromTheAlias()
    {
        var mdns = new Uri("http://aula-docente.local:8080/");

        RuntimeSnapshot snapshot = RuntimeSnapshot.Sharing(
            aliasAddress: null,
            mdnsAddress: mdns,
            primaryIpAddress: new Uri("http://192.168.1.20:8080/"),
            alternativeAddresses: null,
            AliasStatus.Unavailable);

        Assert.AreEqual(mdns, snapshot.MdnsAddress);
        Assert.IsNull(snapshot.AliasAddress);
    }

    [TestMethod]
    public void ErrorSnapshotCannotOpenMainWindow()
    {
        RuntimeSnapshot snapshot = RuntimeSnapshot.Error("Engine.StartTimeout");

        Assert.AreEqual(RuntimeState.Error, snapshot.State);
        Assert.AreEqual("Engine.StartTimeout", snapshot.LastFailure);
        Assert.IsFalse(snapshot.CanOpenMainWindow);
    }

    [TestMethod]
    public void NoPrivateNetworkSnapshotCanOpenMainWindowWithoutAddresses()
    {
        RuntimeSnapshot snapshot = RuntimeSnapshot.NoPrivateNetwork();

        Assert.AreEqual(RuntimeState.NoPrivateNetwork, snapshot.State);
        Assert.IsNull(snapshot.MdnsAddress);
        Assert.IsNull(snapshot.AliasAddress);
        Assert.IsNull(snapshot.ComputerNameAddress);
        Assert.IsNull(snapshot.PrimaryIpAddress);
        Assert.IsEmpty(snapshot.AlternativeAddresses);
        Assert.AreEqual(AliasStatus.NotApplicable, snapshot.AliasStatus);
        Assert.IsTrue(snapshot.CanOpenMainWindow);
    }

    [TestMethod]
    public void StateMachineAcceptsEveryContractTransition()
    {
        RuntimeSnapshot sharing = RuntimeSnapshot.Sharing(
            aliasAddress: null,
            mdnsAddress: null,
            primaryIpAddress: new Uri("http://192.168.1.20:8080/"),
            alternativeAddresses: null,
            AliasStatus.Unavailable);
        var machine = new RuntimeStateMachine();

        machine.TransitionTo(sharing);
        machine.TransitionTo(RuntimeSnapshot.NoPrivateNetwork());
        machine.TransitionTo(RuntimeSnapshot.Starting());
        machine.TransitionTo(sharing);
        machine.TransitionTo(RuntimeSnapshot.Stopped());
        machine.TransitionTo(RuntimeSnapshot.Starting());
        machine.TransitionTo(RuntimeSnapshot.Error("Engine.Exited"));
        machine.TransitionTo(RuntimeSnapshot.Starting());

        Assert.AreEqual(RuntimeState.Starting, machine.Current.State);
    }

    [TestMethod]
    public void StateMachineRejectsTransitionOutsideContract()
    {
        var machine = new RuntimeStateMachine();

        InvalidOperationException exception = Assert.Throws<InvalidOperationException>(
            () => machine.TransitionTo(RuntimeSnapshot.Stopped()));

        StringAssert.Contains(exception.Message, "Starting -> Stopped");
        Assert.AreEqual(RuntimeState.Starting, machine.Current.State);
    }

    [TestMethod]
    public void StateMachineNotifiesObserversAfterTransition()
    {
        var machine = new RuntimeStateMachine();
        RuntimeSnapshot? observed = null;
        machine.SnapshotChanged += (_, eventArgs) => observed = eventArgs.Snapshot;
        RuntimeSnapshot expected = RuntimeSnapshot.NoPrivateNetwork();

        machine.TransitionTo(expected);

        Assert.AreSame(expected, observed);
    }
}
