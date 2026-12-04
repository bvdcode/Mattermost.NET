using Mattermost.Models.Federation;
using System.Net;
using System.Text.Json;

namespace Mattermost.Tests
{
    public class RemoteClusterAdministrationTests
    {
        private const string cluster = """
            {"remote_id":"remote-1","name":"peer","display_name":"Remote office","default_team_id":"team-1","create_at":1795000000000,
             "last_global_user_sync_at":1795000043210,"options":256,"plugin_id":"plugin-a","token":"","remote_token":""}
            """;

        [Test]
        public async Task ListsRemoteClustersUsingNativeQueryFiltersAsync()
        {
            using HttpClient http = ApiTestHttp.Create((request, _) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Get));
                Assert.That(request.Content, Is.Null);
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo(
                    "/chat/api/v4/remotecluster?page=2&per_page=12&in_channel=channel%2Fone&not_in_channel=channel-two&topic=shared%20channels"
                    + "&creator_id=user-1&plugin_id=plugin-a&exclude_offline=true&only_confirmed=true&only_plugins=true&include_deleted=true"));
                return Task.FromResult(ApiTestHttp.Json(HttpStatusCode.OK, "[" + cluster + "]"));
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            RemoteCluster result = (await client.GetRemoteClustersAsync(2, 12, new RemoteClusterQuery
            {
                InChannelId = " channel/one ",
                NotInChannelId = "channel-two",
                Topic = "shared channels",
                CreatorId = "user-1",
                PluginId = "plugin-a",
                ExcludeOffline = true,
                OnlyConfirmed = true,
                OnlyPlugins = true,
                IncludeDeleted = true
            })).Single();
            Assert.Multiple(() =>
            {
                Assert.That(result.RemoteId, Is.EqualTo("remote-1"));
                Assert.That(result.DefaultTeamId, Is.EqualTo("team-1"));
                Assert.That(result.CreatedAt, Is.EqualTo(1795000000000L));
                Assert.That(result.LastGlobalUserSyncAt, Is.EqualTo(1795000043210L));
                Assert.That(result.Options, Is.EqualTo(256));
            });
        }

        [TestCase(true)]
        [TestCase(false)]
        public async Task CreatesInvitationWithOptionalServerGeneratedPasswordAsync(bool generatePassword)
        {
            using HttpClient http = ApiTestHttp.Create(async (request, token) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Post));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo("/chat/api/v4/remotecluster"));
                using JsonDocument body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));
                JsonElement json = body.RootElement;
                Assert.Multiple(() =>
                {
                    Assert.That(json.GetProperty("name").GetString(), Is.EqualTo("peer"));
                    Assert.That(json.GetProperty("default_team_id").GetString(), Is.EqualTo("team-1"));
                    Assert.That(json.GetProperty("display_name").GetString(), Is.EqualTo("Remote office"));
                    Assert.That(json.GetProperty("password").GetString(), Is.EqualTo(generatePassword ? null : " exact fixture "));
                    Assert.That(json.TryGetProperty("token", out _), Is.False);
                });
                string generated = generatePassword ? ",\"password\":\"server fixture\"" : string.Empty;
                return ApiTestHttp.Json(HttpStatusCode.Created, "{\"remote_cluster\":" + cluster + ",\"invite\":\"encrypted-fixture\""
                    + generated + "}");
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            RemoteClusterInvitation invitation = await client.CreateRemoteClusterAsync(" peer ", "team-1", "Remote office",
                generatePassword ? null : " exact fixture ");
            Assert.That(invitation.RemoteCluster.RemoteId, Is.EqualTo("remote-1"));
            Assert.That(invitation.Invite, Is.EqualTo("encrypted-fixture"));
            Assert.That(invitation.Password, Is.EqualTo(generatePassword ? "server fixture" : null));
        }

        [Test]
        public async Task GeneratesJsonStringAndAcceptsOpaqueInvitationAsync()
        {
            using HttpClient http = ApiTestHttp.Create(async (request, token) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Post));
                using JsonDocument body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));
                JsonElement json = body.RootElement;
                Assert.That(json.GetProperty("password").GetString(), Is.EqualTo(" exact fixture "));
                if (request.RequestUri!.PathAndQuery == "/chat/api/v4/remotecluster/remote-1/generate_invite")
                {
                    Assert.That(json.EnumerateObject().Count(), Is.EqualTo(1));
                    return ApiTestHttp.Json(HttpStatusCode.Created, "\"encrypted-fixture\"");
                }
                Assert.That(request.RequestUri.PathAndQuery, Is.EqualTo("/chat/api/v4/remotecluster/accept_invite"));
                Assert.That(json.GetProperty("invite").GetString(), Is.EqualTo("encrypted-fixture"));
                Assert.That(json.GetProperty("default_team_id").GetString(), Is.EqualTo("team-1"));
                Assert.That(json.GetProperty("name").GetString(), Is.EqualTo("peer"));
                return ApiTestHttp.Json(HttpStatusCode.Created, cluster);
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            string invite = await client.GenerateRemoteClusterInviteAsync("remote-1", " exact fixture ");
            RemoteCluster accepted = await client.AcceptRemoteClusterInviteAsync(invite, " exact fixture ", "peer", "team-1");
            Assert.That(accepted.DefaultTeamId, Is.EqualTo("team-1"));
        }

        [Test]
        public async Task ReadsPatchesAndSoftDeletesRemoteConnectionAsync()
        {
            using HttpClient http = ApiTestHttp.Create(async (request, token) =>
            {
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo("/chat/api/v4/remotecluster/remote%2Fone"));
                if (request.Method.Method == "PATCH")
                {
                    using JsonDocument body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));
                    Assert.That(body.RootElement.GetProperty("display_name").GetString(), Is.Empty);
                    Assert.That(body.RootElement.TryGetProperty("default_team_id", out _), Is.False);
                    return ApiTestHttp.Json(HttpStatusCode.OK, cluster);
                }
                Assert.That(request.Content, Is.Null);
                return request.Method.Method switch
                {
                    "GET" => ApiTestHttp.Json(HttpStatusCode.OK, cluster),
                    "DELETE" => ApiTestHttp.Json(HttpStatusCode.OK, """{"status":"OK"}"""),
                    _ => throw new AssertionException("Unexpected federation method.")
                };
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            Assert.That((await client.GetRemoteClusterAsync("remote/one")).RemoteId, Is.EqualTo("remote-1"));
            Assert.That((await client.PatchRemoteClusterAsync("remote/one", displayName: "")).DefaultTeamId, Is.EqualTo("team-1"));
            await client.DeleteRemoteClusterAsync("remote/one");
        }
    }
}
