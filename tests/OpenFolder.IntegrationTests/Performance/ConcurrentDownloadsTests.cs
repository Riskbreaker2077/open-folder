using OpenFolder.IntegrationTests.Fixtures;

namespace OpenFolder.IntegrationTests.Performance;

[TestClass]
public sealed class ConcurrentDownloadsTests
{
    [TestMethod]
    [TestCategory("Performance")]
    public async Task ThirtyClientsDownloadTenMegabytesWithoutServerErrors()
    {
        await using HfsFixture fixture = await HfsFixture.StartAsync();
        string file = Path.Combine(fixture.SharedFolder, "material-10mb.bin");
        await using (FileStream output = new(
            file,
            FileMode.CreateNew,
            FileAccess.Write,
            FileShare.None,
            bufferSize: 81920,
            useAsync: true))
        {
            output.SetLength(10 * 1024 * 1024);
        }

        Task<long>[] downloads = Enumerable.Range(0, 30)
            .Select(_ => DownloadAsync(fixture.Client))
            .ToArray();
        long[] lengths = await Task.WhenAll(downloads)
            .WaitAsync(TimeSpan.FromSeconds(30));

        Assert.IsTrue(lengths.All(length => length == 10 * 1024 * 1024));
    }

    private static async Task<long> DownloadAsync(HttpClient client)
    {
        using HttpResponseMessage response = await client.GetAsync(
            "material-10mb.bin",
            HttpCompletionOption.ResponseHeadersRead);
        response.EnsureSuccessStatusCode();
        await using Stream input = await response.Content.ReadAsStreamAsync();
        long total = 0;
        byte[] buffer = new byte[81920];
        int read;
        while ((read = await input.ReadAsync(buffer)) > 0)
        {
            total += read;
        }

        return total;
    }
}
