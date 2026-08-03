using System.Net;
using System.Net.Http.Headers;
using System.Text;
using OpenFolder.IntegrationTests.Fixtures;

namespace OpenFolder.IntegrationTests.E2E;

[TestClass]
public sealed class HfsReadOnlyE2ETests
{
    [TestMethod]
    public async Task AnonymousClientCanListAndDownloadButCannotMutateOrAdminister()
    {
        await using HfsFixture fixture = await HfsFixture.StartAsync();
        string markerPath = Path.Combine(fixture.SharedFolder, "guia.txt");
        await File.WriteAllTextAsync(markerPath, "material de clase");

        using HttpResponseMessage listing =
            await fixture.Client.GetAsync("?get=list");
        string listBody = await listing.Content.ReadAsStringAsync();
        Assert.AreEqual(HttpStatusCode.OK, listing.StatusCode);
        StringAssert.Contains(listBody, "guia.txt");

        using HttpResponseMessage download =
            await fixture.Client.GetAsync("guia.txt");
        Assert.AreEqual(HttpStatusCode.OK, download.StatusCode);
        Assert.AreEqual(
            "material de clase",
            await download.Content.ReadAsStringAsync());

        using var put = new HttpRequestMessage(HttpMethod.Put, "inyectado.txt")
        {
            Content = new StringContent("no permitido", Encoding.UTF8),
        };
        using HttpResponseMessage putResponse =
            await fixture.Client.SendAsync(put);
        Assert.IsFalse(putResponse.IsSuccessStatusCode);
        Assert.IsFalse(File.Exists(
            Path.Combine(fixture.SharedFolder, "inyectado.txt")));

        using var multipart = new MultipartFormDataContent();
        var uploadContent = new ByteArrayContent("no permitido"u8.ToArray());
        uploadContent.Headers.ContentType =
            new MediaTypeHeaderValue("text/plain");
        multipart.Add(uploadContent, "upload", "subido.txt");
        using HttpResponseMessage upload =
            await fixture.Client.PostAsync("", multipart);
        Assert.IsFalse(upload.IsSuccessStatusCode);
        Assert.IsFalse(File.Exists(
            Path.Combine(fixture.SharedFolder, "subido.txt")));

        using HttpResponseMessage deletion =
            await fixture.Client.DeleteAsync("guia.txt");
        Assert.IsFalse(deletion.IsSuccessStatusCode);
        Assert.IsTrue(File.Exists(markerPath));
        Assert.AreEqual(
            "material de clase",
            await File.ReadAllTextAsync(markerPath));

        using HttpResponseMessage admin = await fixture.Client.PostAsync(
            "~/api/get_config",
            new StringContent("{}", Encoding.UTF8, "application/json"));
        Assert.AreEqual(HttpStatusCode.Unauthorized, admin.StatusCode);
    }
}
