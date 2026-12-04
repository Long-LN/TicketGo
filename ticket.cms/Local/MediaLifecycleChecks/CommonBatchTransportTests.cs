using System.Net;
using APIClient.Ticket.CDN.APIClient;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Xunit;
using MediaRequest = APIClient.Ticket.CDN.Models.ClientRequest.TicketAPIsCDN;

namespace MediaLifecycleChecks;

// Real MediaClient with a controlled HTTP handler. No network, object writes or automatic retries.
public sealed class CommonBatchTransportTests
{
    [Fact]
    public async Task ReversedHttpCompletionStillReturnsPerFileInputOrder()
    {
        using var transport = new BatchReplies();
        using var http = new HttpClient(transport);
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["APIClient:TicketAPIsCDN"] = "http://localhost:5612/"
        }).Build();
        var client = new MediaClient(http, configuration);
        var upload = client.UploadMultiImage(new MediaRequest.UploadMultiImageRequestData { FilePath = "Staff", Files = transport.Files });
        await transport.AllStarted.Task.WaitAsync(TimeSpan.FromSeconds(10));
        transport.Replies["two.png"].SetResult(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("{\"ResponseCode\":-600,\"Status\":false,\"Description\":\"Invalid owned fixture\"}")
        });
        Assert.False(upload.IsCompleted);
        transport.Replies["one.png"].SetResult(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("{\"ResponseCode\":1,\"Status\":true,\"Extend\":\"http://localhost:9100/fixture-one.png\"}")
        });
        var results = (await upload).ToArray();
        Assert.Equal(new[] { 1, -600 }, results.Select(value => value.ResponseCode));
        Assert.Equal("http://localhost:9100/fixture-one.png", results[0].Extend);
        Assert.Equal(2, transport.CallCount);
    }

    [Fact]
    public async Task TransportLossAfterSuccessfulSiblingRemainsAnExceptionAndDoesNotRetry()
    {
        using var transport = new BatchReplies();
        using var http = new HttpClient(transport);
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["APIClient:TicketAPIsCDN"] = "http://localhost:5612/"
        }).Build();
        var client = new MediaClient(http, configuration);
        var upload = client.UploadMultiImage(new MediaRequest.UploadMultiImageRequestData { FilePath = "Staff", Files = transport.Files });
        await transport.AllStarted.Task.WaitAsync(TimeSpan.FromSeconds(10));
        transport.Replies["one.png"].SetResult(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("{\"ResponseCode\":1,\"Status\":true,\"Extend\":\"http://localhost:9100/fixture-one.png\"}")
        });
        var failure = new HttpRequestException("Owned fixture reply lost after sibling success");
        transport.Replies["two.png"].SetException(failure);
        Assert.Same(failure, await Assert.ThrowsAsync<HttpRequestException>(() => upload));
        Assert.Equal(2, transport.CallCount);
        // This checks existing failure semantics, not recovery of the successful sibling identity.
        // That identity is not returned by WhenAll when another task throws; do not claim full recovery.
    }

    private sealed class BatchReplies : HttpMessageHandler
    {
        internal readonly Dictionary<string, TaskCompletionSource<HttpResponseMessage>> Replies = new()
        {
            ["one.png"] = new(TaskCreationOptions.RunContinuationsAsynchronously),
            ["two.png"] = new(TaskCreationOptions.RunContinuationsAsynchronously)
        };
        internal readonly TaskCompletionSource<bool> AllStarted = new(TaskCreationOptions.RunContinuationsAsynchronously);
        internal readonly List<IFormFile> Files = new()
        {
            new FormFile(new MemoryStream(new byte[] { 1 }), 0, 1, "File", "one.png") { Headers = new HeaderDictionary(), ContentType = "image/png" },
            new FormFile(new MemoryStream(new byte[] { 2 }), 0, 1, "File", "two.png") { Headers = new HeaderDictionary(), ContentType = "image/png" }
        };
        internal int CallCount;

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Assert.Equal("http://localhost:5612/v1.0/UploadObject", request.RequestUri!.AbsoluteUri);
            var content = Assert.IsType<MultipartFormDataContent>(request.Content);
            var file = Assert.Single(content.Where(value => value.Headers.ContentDisposition?.Name?.Trim('"') == "File"));
            var filename = file.Headers.ContentDisposition!.FileName!.Trim('"');
            if (Interlocked.Increment(ref CallCount) == 2)
            {
                AllStarted.SetResult(true);
            }
            return Replies[filename].Task.WaitAsync(cancellationToken);
        }
    }
}
