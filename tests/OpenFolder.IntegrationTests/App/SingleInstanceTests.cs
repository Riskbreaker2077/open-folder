using OpenFolder.App.Bootstrap;

namespace OpenFolder.IntegrationTests.App;

[TestClass]
public sealed class SingleInstanceTests
{
    [TestMethod]
    public async Task SecondCoordinatorSignalsPrimaryWithoutTakingOwnership()
    {
        string scope = Guid.NewGuid().ToString("N");
        var activated = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);
        await using SingleInstanceCoordinator primary =
            SingleInstanceCoordinator.Acquire(scope, () => activated.TrySetResult());

        await using SingleInstanceCoordinator secondary =
            SingleInstanceCoordinator.Acquire(scope, () => { });

        Assert.IsTrue(primary.IsPrimary);
        Assert.IsFalse(secondary.IsPrimary);
        await activated.Task.WaitAsync(TimeSpan.FromSeconds(2));
    }

    [TestMethod]
    public async Task OwnershipCanBeAcquiredAfterPrimaryIsDisposed()
    {
        string scope = Guid.NewGuid().ToString("N");
        var primary = SingleInstanceCoordinator.Acquire(scope, () => { });
        Assert.IsTrue(primary.IsPrimary);
        await primary.DisposeAsync();

        await using SingleInstanceCoordinator replacement =
            SingleInstanceCoordinator.Acquire(scope, () => { });

        Assert.IsTrue(replacement.IsPrimary);
    }
}
