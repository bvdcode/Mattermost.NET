using Mattermost.Exceptions;
using Mattermost.Models.OAuth;
using System.Net;
using System.Text.Json;

namespace Mattermost.Tests
{
    [TestFixture]
    internal class OutgoingOAuthConnectionTests
    {
        private const string Root = "/chat/api/v4/oauth/outgoing_connections";
        private const string Item = Root + "/connection%2F1";
        private const string Connection = "{\"id\":\"connection/1\",\"creator_id\":\"user-1\",\"create_at\":4200000000000,\"name\":\"Reports\","
            + "\"client_id\":\"reports-app\",\"oauth_token_url\":\"https://issuer.example/token\",\"grant_type\":\"client_credentials\","
            + "\"audiences\":[\"https://receiver.example\"]}";

        [Test]
        public async Task List_UsesTeamCursorAndExactAudienceFilters()
        {
            const string query = "?limit=15&team_id=team%2F1&from_id=cursor%2F1&audience=https%3A%2F%2Freceiver.example%2Ftests%3Fa%3D1%26b%3D2";
            using HttpClient http = ApiTestHttp.Create((request, _) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Get));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo(Root + query));
                Assert.That(request.Content, Is.Null);
                return Task.FromResult(ApiTestHttp.Json(HttpStatusCode.OK, "[" + Connection + "]"));
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            OutgoingOAuthConnection connection = (await client.GetOutgoingOAuthConnectionsAsync("team/1", 15, "cursor/1",
                "https://receiver.example/tests?a=1&b=2")).Single();
            Assert.That(connection.Id, Is.EqualTo("connection/1"));
            Assert.That(connection.GrantType, Is.EqualTo("client_credentials"));
            Assert.That(connection.CreatedAt, Is.EqualTo(4200000000000));
        }

        [TestCase("GET")]
        [TestCase("DELETE")]
        public async Task Item_UsesNativeRouteWithoutABody(string method)
        {
            using HttpClient http = ApiTestHttp.Create((request, _) =>
            {
                Assert.That(request.Method.Method, Is.EqualTo(method));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo(Item));
                Assert.That(request.Content, Is.Null);
                return Task.FromResult(ApiTestHttp.Json(HttpStatusCode.OK, method == "GET" ? Connection : "{\"status\":\"OK\"}"));
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            if (method == "GET")
            {
                OutgoingOAuthConnection result = await client.GetOutgoingOAuthConnectionAsync(" connection/1 ");
                Assert.That(result.OAuthTokenUrl, Is.EqualTo("https://issuer.example/token"));
                Assert.That(result.Audiences.Single(), Is.EqualTo("https://receiver.example"));
            }
            else { await client.DeleteOutgoingOAuthConnectionAsync(" connection/1 "); }
        }

        [Test]
        public async Task Create_SendsCredentialsOnlyInTheRequest()
        {
            OutgoingOAuthConnectionSettings settings = new OutgoingOAuthConnectionSettings
            {
                Name = "Reports", ClientId = "reports-app", ClientSecret = "test-secret",
                OAuthTokenUrl = "https://issuer.example/token", GrantType = "client_credentials", Audiences = new[] { "https://receiver.example" }
            };
            using HttpClient http = ApiTestHttp.Create(async (request, token) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Post));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo(Root));
                using JsonDocument body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));
                Assert.That(body.RootElement.GetProperty("client_secret").GetString(), Is.EqualTo("test-secret"));
                Assert.That(body.RootElement.GetProperty("audiences")[0].GetString(), Is.EqualTo("https://receiver.example"));
                Assert.That(body.RootElement.EnumerateObject().Count(), Is.EqualTo(6));
                return ApiTestHttp.Json(HttpStatusCode.Created, Connection);
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            JsonElement result = JsonSerializer.SerializeToElement(await client.CreateOutgoingOAuthConnectionAsync(settings));
            Assert.That(result.GetProperty("name").GetString(), Is.EqualTo("Reports"));
            Assert.That(result.TryGetProperty("client_secret", out _), Is.False);
            Assert.That(result.TryGetProperty("credentials_password", out _), Is.False);
        }

        [Test]
        public async Task Update_MatchesBodyIdentifierAndOmitsUnsetCredentials()
        {
            using HttpClient http = ApiTestHttp.Create(async (request, token) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Put));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo(Item));
                using JsonDocument body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));
                Assert.That(body.RootElement.GetProperty("id").GetString(), Is.EqualTo("connection/1"));
                Assert.That(body.RootElement.GetProperty("name").GetString(), Is.EqualTo("Renamed"));
                Assert.That(body.RootElement.EnumerateObject().Count(), Is.EqualTo(2));
                return ApiTestHttp.Json(HttpStatusCode.OK, Connection);
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            Assert.That((await client.UpdateOutgoingOAuthConnectionAsync(" connection/1 ",
                new OutgoingOAuthConnectionSettings { Name = "Renamed" })).Id, Is.EqualTo("connection/1"));
        }

        [TestCase(false, "{\"client_id\":\"reports-app\",\"client_secret\":\"test-secret\"}")]
        [TestCase(true, "{\"id\":\"connection/1\"}")]
        public async Task Validate_SupportsDraftSettingsAndAnExistingIdentifier(bool savedConnection, string payload)
        {
            using HttpClient http = ApiTestHttp.Create(async (request, token) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Post));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo(Root + "/validate"));
                Assert.That(await request.Content!.ReadAsStringAsync(token), Is.EqualTo(payload));
                return ApiTestHttp.Json(HttpStatusCode.OK, "{\"status\":\"OK\"}");
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            if (savedConnection) { await client.ValidateOutgoingOAuthConnectionAsync(connectionId: " connection/1 "); }
            else { await client.ValidateOutgoingOAuthConnectionAsync(new OutgoingOAuthConnectionSettings { ClientId = "reports-app", ClientSecret = "test-secret" }); }
        }

        [Test]
        public async Task Validate_PropagatesUpstreamFailure()
        {
            using HttpClient http = ApiTestHttp.Create((_, _) => Task.FromResult(ApiTestHttp.Json(HttpStatusCode.BadGateway,
                "{\"message\":\"Provider unavailable.\"}")));
            using MattermostClient client = ApiTestHttp.Client(http);
            MattermostClientException? error = await Assert.ThrowsAsync<MattermostClientException>(() =>
                client.ValidateOutgoingOAuthConnectionAsync(connectionId: "id"));
            Assert.That(error!.StatusCode, Is.EqualTo(HttpStatusCode.BadGateway));
            Assert.That(error.Message, Is.EqualTo("Provider unavailable."));
        }
    }
}
