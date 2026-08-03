using System.Net;
using System.Net.Http.Headers;
using OpenFolder.Core.Engine;

namespace OpenFolder.IntegrationTests.Engine;

[TestClass]
public sealed class HfsHealthProbeTests
{
    [TestMethod]
    public async Task ProbeAsyncAcceptsSupportedHfsServerHeader()
    {
        using var client = new HttpClient(
            new StubHandler(HttpStatusCode.OK, "HFS", "3.2.2"));
        using var probe = new HfsHealthProbe(client);

        HfsHealthResult result = await probe.ProbeAsync(
            new Uri("http://127.0.0.1:8080/"),
            "3.2.2");

        Assert.IsTrue(result.IsHealthy);
        Assert.IsNull(result.ErrorCode);
    }

    [TestMethod]
    public async Task ProbeAsyncRejectsDifferentServerOrVersion()
    {
        using var client = new HttpClient(
            new StubHandler(HttpStatusCode.OK, "OtherServer", "1.0"));
        using var probe = new HfsHealthProbe(client);

        HfsHealthResult result = await probe.ProbeAsync(
            new Uri("http://127.0.0.1:8080/"),
            "3.2.2");

        Assert.IsFalse(result.IsHealthy);
        Assert.AreEqual("Engine.Incompatible", result.ErrorCode);
    }

    private sealed class StubHandler(
        HttpStatusCode statusCode,
        string product,
        string version) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            var response = new HttpResponseMessage(statusCode)
            {
                RequestMessage = request,
                Content = new StringContent("fixture"),
            };
            response.Headers.Server.Add(new ProductInfoHeaderValue(product, version));
            return Task.FromResult(response);
        }
    }
}
