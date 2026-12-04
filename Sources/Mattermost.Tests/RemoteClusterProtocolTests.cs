using Mattermost.Exceptions;
using Mattermost.Models;
using Mattermost.Models.Federation;
using System.Net;
using System.Text.Json;

namespace Mattermost.Tests
{
    public class RemoteClusterProtocolTests
    {
        private const string remoteId = "test-remote";
        private const string peerToken = "peer-token-fixture";

        [Test]
        public async Task SendsHeartbeatWithSameIdentifierInHeaderAndFrameAsync()
        {
            using HttpClient http = CreatePeerTransport(async (request, token) =>
            {
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo("/chat/api/v4/remotecluster/ping"));
                Assert.That(request.Content!.Headers.ContentType!.MediaType, Is.EqualTo("application/json"));
                using JsonDocument body = JsonDocument.Parse(await request.Content.ReadAsStringAsync(token));
                JsonElement frame = body.RootElement;
                JsonElement message = frame.GetProperty("msg");
                long sentAt = message.GetProperty("payload").GetProperty("sent_at").GetInt64();
                Assert.Multiple(() =>
                {
                    Assert.That(frame.GetProperty("remote_id").GetString(), Is.EqualTo(remoteId));
                    Assert.That(message.GetProperty("id").GetString(), Does.Match("^[a-z0-9]{26}$"));
                    Assert.That(message.GetProperty("topic").GetString(), Is.EqualTo("ping"));
                    Assert.That(message.GetProperty("create_at").GetInt64(), Is.EqualTo(sentAt));
                    Assert.That(sentAt, Is.GreaterThan(1700000000000L));
                });
                return ApiTestHttp.Json(HttpStatusCode.OK, JsonSerializer.Serialize(new { sent_at = sentAt, recv_at = sentAt + 10 }));
            });
            using RemoteProtocolTestClient client = new RemoteProtocolTestClient(http);
            RemoteClusterCredentials credentials = new RemoteClusterCredentials(remoteId, peerToken);
            RemoteClusterPing ping = await client.PingRemoteClusterAsync(credentials);
            Assert.That(ping.ReceivedAt - ping.SentAt, Is.EqualTo(10));
            Assert.That(JsonSerializer.Serialize(credentials), Does.Not.Contain(peerToken));
        }

        [Test]
        public async Task SendsMessageAndReceivesProtocolFailureInSuccessfulHttpResponseAsync()
        {
            using HttpClient http = CreatePeerTransport(async (request, token) =>
            {
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo("/chat/api/v4/remotecluster/msg"));
                using JsonDocument body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));
                JsonElement frame = body.RootElement;
                JsonElement message = frame.GetProperty("msg");
                Assert.Multiple(() =>
                {
                    Assert.That(frame.GetProperty("remote_id").GetString(), Is.EqualTo(remoteId));
                    Assert.That(message.GetProperty("id").GetString(), Is.EqualTo("message-1"));
                    Assert.That(message.GetProperty("topic").GetString(), Is.EqualTo("diagnostic-fixture"));
                    Assert.That(message.GetProperty("payload").GetProperty("state").GetString(), Is.EqualTo("ready"));
                });
                return ApiTestHttp.Json(HttpStatusCode.OK, """{"status":"FAIL","err":"No subscriber","payload":{"acknowledged":false}}""");
            });
            using RemoteProtocolTestClient client = new RemoteProtocolTestClient(http);
            RemoteClusterMessageResponse response = await client.SendRemoteClusterMessageAsync(new RemoteClusterCredentials(remoteId, peerToken),
                new RemoteClusterMessage
                {
                    Id = "message-1",
                    Topic = "diagnostic-fixture",
                    CreatedAt = 1795000000000L,
                    Payload = JsonSerializer.SerializeToElement(new { state = "ready" })
                });
            Assert.Multiple(() =>
            {
                Assert.That(response.Status, Is.EqualTo("FAIL"));
                Assert.That(response.Error, Is.EqualTo("No subscriber"));
                Assert.That(response.Payload!.Value.GetProperty("acknowledged").GetBoolean(), Is.False);
            });
        }

        [Test]
        public async Task SendsNativeConfirmationAndAcceptsBodylessSuccessAsync()
        {
            using HttpClient http = CreatePeerTransport(async (request, token) =>
            {
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo("/chat/api/v4/remotecluster/confirm_invite"));
                using JsonDocument body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));
                JsonElement message = body.RootElement.GetProperty("msg");
                Assert.That(message.GetProperty("topic").GetString(), Is.EqualTo("invitation"));
                Assert.That(message.GetProperty("payload").GetProperty("version").GetInt32(), Is.EqualTo(3));
                return new HttpResponseMessage(HttpStatusCode.OK);
            });
            using RemoteProtocolTestClient client = new RemoteProtocolTestClient(http);
            await client.ConfirmRemoteClusterInviteAsync(new RemoteClusterCredentials(remoteId, peerToken),
                JsonSerializer.SerializeToElement(new { version = 3 }));
        }

        [TestCase(true)]
        [TestCase(false)]
        public async Task SendsBinaryUploadAndOnlyReturnsFileAtCompletionAsync(bool complete)
        {
            byte[] expected = [0, 1, 255];
            using HttpClient http = CreatePeerTransport(async (request, token) =>
            {
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo("/chat/api/v4/remotecluster/upload/upload-1"));
                Assert.That(request.Content!.Headers.ContentType!.MediaType, Is.EqualTo("application/octet-stream"));
                Assert.That(await request.Content.ReadAsByteArrayAsync(token), Is.EqualTo(expected));
                return complete
                    ? ApiTestHttp.Json(HttpStatusCode.OK, """{"id":"file-1","name":"file.dat"}""")
                    : new HttpResponseMessage(HttpStatusCode.NoContent);
            });
            using RemoteProtocolTestClient client = new RemoteProtocolTestClient(http);
            using MemoryStream data = new MemoryStream(expected);
            FileDetails? file = await client.UploadRemoteClusterDataAsync(new RemoteClusterCredentials(remoteId, peerToken), "upload-1", data);
            Assert.That(file?.Id, Is.EqualTo(complete ? "file-1" : null));
            Assert.That(data.CanRead, Is.False);
        }

        [Test]
        public async Task PostsProfileImageInNativeMultipartFieldAsync()
        {
            byte[] expected = [137, 80, 78, 71];
            using HttpClient http = CreatePeerTransport(async (request, token) =>
            {
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo("/chat/api/v4/remotecluster/user-1/image"));
                MultipartFormDataContent form = (MultipartFormDataContent)request.Content!;
                HttpContent field = form.Single();
                Assert.That(field.Headers.ContentDisposition!.Name!.Trim('"'), Is.EqualTo("image"));
                Assert.That(field.Headers.ContentDisposition!.FileName!.Trim('"'), Is.EqualTo("image.png"));
                Assert.That(await field.ReadAsByteArrayAsync(token), Is.EqualTo(expected));
                return ApiTestHttp.Json(HttpStatusCode.OK, """{"status":"OK"}""");
            });
            using RemoteProtocolTestClient client = new RemoteProtocolTestClient(http);
            using MemoryStream image = new MemoryStream(expected);
            await client.SetRemoteClusterProfileImageAsync(new RemoteClusterCredentials(remoteId, peerToken), "user-1", "image.png", image);
            Assert.That(image.CanRead, Is.False);
        }

        [Test]
        public async Task TreatsRedirectAsFailedPeerRequestAsync()
        {
            int requests = 0;
            using HttpClient http = CreatePeerTransport((_, _) =>
            {
                requests++;
                HttpResponseMessage result = ApiTestHttp.Json(HttpStatusCode.TemporaryRedirect, """{"message":"Redirect"}""");
                result.Headers.Location = new Uri("https://another.example");
                return Task.FromResult(result);
            });
            using RemoteProtocolTestClient client = new RemoteProtocolTestClient(http);
            MattermostClientException? error = await Assert.ThrowsAsync<MattermostClientException>(() =>
                client.PingRemoteClusterAsync(new RemoteClusterCredentials(remoteId, peerToken)));
            Assert.Multiple(() =>
            {
                Assert.That(error!.StatusCode, Is.EqualTo(HttpStatusCode.TemporaryRedirect));
                Assert.That(requests, Is.EqualTo(1));
                Assert.That(error.RequestUri, Does.Not.Contain(peerToken));
            });
        }

        private static HttpClient CreatePeerTransport(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> respond)
        {
            return new HttpClient(new DelegateHttpMessageHandler((request, token) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Post));
                Assert.That(request.Headers.Authorization, Is.Null);
                Assert.That(request.Headers.GetValues("X-RemoteCluster-Id").Single(), Is.EqualTo(remoteId));
                Assert.That(request.Headers.GetValues("X-RemoteCluster-Token").Single(), Is.EqualTo(peerToken));
                return respond(request, token);
            }));
        }
    }
}
