using Mattermost.Exceptions;
using Mattermost.Models;
using System.Net;
using System.Net.Http.Headers;

namespace Mattermost.Tests
{
    [TestFixture]
    internal class PublicDownloadTests
    {
        private const string Server = "https://mattermost.example/chat";
        private const string PublicLinkHash = "a+b/=& #";
        private const string PublicFilePath = "/chat/files/file%2Fid/public?h=a%2Bb%2F%3D%26%20%23";

        [Test]
        public async Task GetPublicFileAsync_DownloadsBytesWithoutAuthorization()
        {
            byte[] expected = { 0, 42, 255 };
            using HttpClient http = new HttpClient(new DelegateHttpMessageHandler((request, _) =>
            {
                AssertRequest(request, HttpMethod.Get, PublicFilePath);
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(expected) });
            }));
            using MattermostClient client = new MattermostClient(Server, "unused-token", http);

            byte[] bytes = await client.GetPublicFileAsync(" file/id ", PublicLinkHash);

            Assert.That(bytes, Is.EqualTo(expected));
        }

        [Test]
        public async Task GetPublicFileHeadersAsync_ReadsNativeHeadersWithoutAuthorization()
        {
            DateTimeOffset lastModified = new DateTimeOffset(2026, 1, 12, 0, 0, 0, TimeSpan.Zero);
            using HttpClient http = new HttpClient(new DelegateHttpMessageHandler((request, _) =>
            {
                AssertRequest(request, HttpMethod.Head, PublicFilePath);
                HttpResponseMessage response = new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(Array.Empty<byte>()) };
                response.Content.Headers.ContentLength = 123;
                response.Content.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
                response.Content.Headers.ContentDisposition = new ContentDispositionHeaderValue("attachment") { FileName = "report.pdf" };
                response.Content.Headers.LastModified = lastModified;
                response.Headers.ETag = new EntityTagHeaderValue("\"version\"");
                return Task.FromResult(response);
            }));
            using MattermostClient client = new MattermostClient(Server, http);

            FileHeaders headers = await client.GetPublicFileHeadersAsync(" file/id ", PublicLinkHash);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(headers.ContentLength, Is.EqualTo(123));
                Assert.That(headers.ContentType, Is.EqualTo("application/pdf"));
                Assert.That(headers.ContentDisposition, Is.EqualTo("attachment; filename=report.pdf"));
                Assert.That(headers.LastModified, Is.EqualTo(lastModified));
                Assert.That(headers.ETag, Is.EqualTo("\"version\""));
            }
        }

        [Test]
        public async Task GetBrandImageAsync_DownloadsBytesWithoutAuthorization()
        {
            byte[] png = { 137, 80, 78, 71, 13, 10, 26, 10 };
            using HttpClient http = new HttpClient(new DelegateHttpMessageHandler((request, _) =>
            {
                AssertRequest(request, HttpMethod.Get, "/chat/api/v4/brand/image");
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(png) });
            }));
            using MattermostClient client = new MattermostClient(Server, "unused-token", http);

            Assert.That(await client.GetBrandImageAsync(), Is.EqualTo(png));
        }

        [Test]
        public async Task GetBrandImageAsync_PreservesNotFoundWithoutAResponseBody()
        {
            using HttpClient http = new HttpClient(new DelegateHttpMessageHandler((_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound))));
            using MattermostClient client = new MattermostClient(Server, http);

            MattermostClientException? error = await Assert.ThrowsAsync<MattermostClientException>(() => client.GetBrandImageAsync());

            Assert.That(error!.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
            Assert.That(error.RequestMethod, Is.EqualTo("GET"));
            Assert.That(error.RequestUri, Is.EqualTo(Server + "/api/v4/brand/image"));
        }

        [Test]
        public async Task PublicFileErrors_PreserveNativeDetailsWithoutExposingTheHash([Values(false, true)] bool headersOnly)
        {
            using HttpClient http = new HttpClient(new DelegateHttpMessageHandler((request, _) =>
            {
                AssertRequest(request, headersOnly ? HttpMethod.Head : HttpMethod.Get, "/chat/files/file-id/public?h=example");
                return Task.FromResult(ApiTestHttp.Json(HttpStatusCode.Forbidden,
                    headersOnly ? "" : "{\"message\":\"Public file links are disabled.\"}"));
            }));
            using MattermostClient client = new MattermostClient(Server, http);

            MattermostClientException? error = await Assert.ThrowsAsync<MattermostClientException>(() => ReadPublicFileAsync(client, headersOnly));

            Assert.That(error!.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
            Assert.That(error.RequestMethod, Is.EqualTo(headersOnly ? "HEAD" : "GET"));
            Assert.That(error.RequestUri, Is.EqualTo(Server + "/files/file-id/public"));
            if (!headersOnly)
            {
                Assert.That(error.Message, Is.EqualTo("Public file links are disabled."));
            }
        }

        [TestCase(null, "example", "fileId")]
        [TestCase(" ", "example", "fileId")]
        [TestCase("file-id", null, "publicLinkHash")]
        [TestCase("file-id", " ", "publicLinkHash")]
        public async Task PublicFileRequests_RejectBlankArguments(string? fileId, string? hash, string parameter)
        {
            using HttpClient http = ApiTestHttp.RejectRequests();
            using MattermostClient client = new MattermostClient(Server, http);

            ArgumentException? downloadError = await Assert.ThrowsAsync<ArgumentException>(() => client.GetPublicFileAsync(fileId!, hash!));
            ArgumentException? headersError = await Assert.ThrowsAsync<ArgumentException>(() => client.GetPublicFileHeadersAsync(fileId!, hash!));

            Assert.That(downloadError!.ParamName, Is.EqualTo(parameter));
            Assert.That(headersError!.ParamName, Is.EqualTo(parameter));
        }

        [Test]
        public async Task PublicDownloads_HonorCancellationBeforeRequest()
        {
            using HttpClient http = ApiTestHttp.RejectRequests();
            using MattermostClient client = new MattermostClient(Server, http);
            CancellationToken canceled = new CancellationToken(true);

            await Assert.ThrowsAsync<OperationCanceledException>(() => client.GetPublicFileAsync("file-id", "example", canceled));
            await Assert.ThrowsAsync<OperationCanceledException>(() => client.GetPublicFileHeadersAsync("file-id", "example", canceled));
            await Assert.ThrowsAsync<OperationCanceledException>(() => client.GetBrandImageAsync(canceled));
        }

        private static Task ReadPublicFileAsync(IMattermostFilesClient client, bool headersOnly) => headersOnly
            ? client.GetPublicFileHeadersAsync("file-id", "example")
            : client.GetPublicFileAsync("file-id", "example");

        private static void AssertRequest(HttpRequestMessage request, HttpMethod method, string pathAndQuery)
        {
            Assert.That(request.Method, Is.EqualTo(method));
            Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo(pathAndQuery));
            Assert.That(request.Headers.Authorization, Is.Null);
            Assert.That(request.Content, Is.Null);
        }
    }
}
