using Mattermost.Models.Channels;
using Mattermost.Models.OAuth;
using System.Net;
using System.Text.Json;

namespace Mattermost.Tests
{
    internal class BoardAndRegistrationTests
    {
        [TestCase(false, "BO")]
        [TestCase(true, "BP")]
        public async Task CreatesOpenOrPrivateBoardUsingNativeTypeAsync(bool isPrivate, string code)
        {
            using HttpClient http = ApiTestHttp.Create(async (request, token) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Post));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo("/chat/api/v4/boards"));
                using JsonDocument body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));
                Assert.That(body.RootElement.GetProperty("team_id").GetString(), Is.EqualTo("team-fixture"));
                Assert.That(body.RootElement.GetProperty("display_name").GetString(), Is.EqualTo("Release Board"));
                Assert.That(body.RootElement.GetProperty("type").GetString(), Is.EqualTo(code));
                Assert.That(body.RootElement.GetProperty("name").GetString(), Is.EqualTo("release-board"));
                if (isPrivate)
                {
                    Assert.That(body.RootElement.GetProperty("header").GetString(), Is.Empty);
                }
                return ApiTestHttp.Json(HttpStatusCode.Created, JsonSerializer.Serialize(new { id = "board-1", type = code, team_id = "team-fixture" }));
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            BoardChannel board = await client.CreateBoardAsync(" team-fixture ", " release-board ", " Release Board ", isPrivate,
                header: isPrivate ? "" : null);
            Assert.That(board.Id, Is.EqualTo("board-1"));
            Assert.That(board.Type, Is.EqualTo(code));
            Assert.That(board.TeamId, Is.EqualTo("team-fixture"));
        }

        [TestCase("none", false)]
        [TestCase("client_secret_post", true)]
        public async Task RegistersUsingRfcFieldsWithoutAnExistingSessionAsync(string method, bool secretIssued)
        {
            const string callback = "fixture-app://callback.example.invalid/complete";
            using HttpClient http = new HttpClient(new DelegateHttpMessageHandler(async (request, token) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Post));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo("/chat/api/v4/oauth/apps/register"));
                Assert.That(request.Headers.Authorization, Is.Null);
                using JsonDocument body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));
                Assert.That(body.RootElement.GetProperty("redirect_uris")[0].GetString(), Is.EqualTo(callback));
                Assert.That(body.RootElement.GetProperty("client_name").GetString(), Is.EqualTo("Fixture App"));
                Assert.That(body.RootElement.GetProperty("client_uri").GetString(), Is.EqualTo("https://fixture.example.invalid/"));
                Assert.That(body.RootElement.GetProperty("token_endpoint_auth_method").GetString(), Is.EqualTo(method));
                Dictionary<string, object> response = new Dictionary<string, object>
                {
                    ["client_id"] = "new-client",
                    ["redirect_uris"] = new[] { callback },
                    ["token_endpoint_auth_method"] = method,
                    ["response_types"] = new[] { "code" },
                    ["grant_types"] = new[] { "authorization_code", "refresh_token" },
                    ["scope"] = "fixture"
                };
                if (secretIssued)
                {
                    response["client_secret"] = "issued-test-fixture";
                }
                return ApiTestHttp.Json(HttpStatusCode.Created, JsonSerializer.Serialize(response));
            }));
            using MattermostClient client = ApiTestHttp.Client(http);
            OAuthClientRegistration registered = await client.RegisterOAuthClientAsync([callback], " Fixture App ",
                "https://fixture.example.invalid/", method);
            Assert.That(registered.ClientId, Is.EqualTo("new-client"));
            Assert.That(registered.RedirectUris, Is.EqualTo(new[] { callback }));
            Assert.That(registered.TokenEndpointAuthMethod, Is.EqualTo(method));
            Assert.That(registered.ClientSecret, Is.EqualTo(secretIssued ? "issued-test-fixture" : null));
            Assert.That(registered.GrantTypes, Is.EqualTo(new[] { "authorization_code", "refresh_token" }));
            Assert.That(registered.Scope, Is.EqualTo("fixture"));
        }
    }
}
