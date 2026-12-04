using Mattermost.Models.AccessControl;
using Mattermost.Models.Responses;
using System.Net;
using System.Text.Json;

namespace Mattermost.Tests
{
    public class AccessControlPolicyTests
    {
        [Test]
        public async Task SavesPolicyWithoutServerOwnedFieldsAsync()
        {
            const string expression = """user.attributes.Department == "Engineering" """;
            using HttpClient http = ApiTestHttp.Create(async (request, token) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Put));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo("/chat/api/v4/access_control_policies?team_id=team%2F1"));
                using JsonDocument body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));
                JsonElement policy = body.RootElement;
                JsonElement rule = policy.GetProperty("rules")[0];
                Assert.Multiple(() =>
                {
                    Assert.That(policy.GetProperty("id").GetString(), Is.Empty);
                    Assert.That(policy.GetProperty("type").GetString(), Is.EqualTo("parent"));
                    Assert.That(policy.GetProperty("name").GetString(), Is.EqualTo("Engineering"));
                    Assert.That(rule.GetProperty("actions")[0].GetString(), Is.EqualTo("membership"));
                    Assert.That(rule.GetProperty("expression").GetString(), Is.EqualTo(expression));
                    Assert.That(rule.GetProperty("metadata").GetProperty("auto_add").GetString(), Is.EqualTo("always"));
                    Assert.That(policy.TryGetProperty("active", out _), Is.False);
                    Assert.That(policy.TryGetProperty("create_at", out _), Is.False);
                    Assert.That(policy.TryGetProperty("revision", out _), Is.False);
                    Assert.That(policy.TryGetProperty("version", out _), Is.False);
                });
                return ApiTestHttp.Json(HttpStatusCode.OK,
                    """{"id":"policy-1","type":"parent","scope":"team","scope_id":"team-1","active":false,"revision":4,"create_at":1795000000000}""");
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            AccessControlPolicy policy = await client.SaveAccessControlPolicyAsync(new AccessControlPolicy
            {
                Name = "Engineering",
                Type = "parent",
                Active = true,
                CreatedAt = 1,
                Revision = 1,
                Version = "0.1",
                Rules =
                [
                    new AccessControlPolicyRule
                    {
                        Actions = ["membership"],
                        Expression = expression,
                        Metadata = new Dictionary<string, JsonElement> { ["auto_add"] = JsonSerializer.SerializeToElement("always") }
                    }
                ]
            }, " team/1 ");
            Assert.Multiple(() =>
            {
                Assert.That(policy.Id, Is.EqualTo("policy-1"));
                Assert.That(policy.ScopeId, Is.EqualTo("team-1"));
                Assert.That(policy.Active, Is.False);
                Assert.That(policy.CreatedAt, Is.EqualTo(1795000000000L));
                Assert.That(policy.Revision, Is.EqualTo(4));
            });
        }

        [TestCase(true)]
        [TestCase(false)]
        public async Task ReadsOrDeletesPolicyWithScopedQueryAsync(bool read)
        {
            using HttpClient http = ApiTestHttp.Create((request, _) =>
            {
                Assert.That(request.Method, Is.EqualTo(read ? HttpMethod.Get : HttpMethod.Delete));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo(read
                    ? "/chat/api/v4/access_control_policies/policy%2F1?channelId=channel%2F2&team_id=team%2F3"
                    : "/chat/api/v4/access_control_policies/policy%2F1?team_id=team%2F3"));
                Assert.That(request.Content, Is.Null);
                return Task.FromResult(ApiTestHttp.Json(HttpStatusCode.OK, read ? """{"id":"policy","type":"parent"}""" : """{"status":"OK"}"""));
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            if (read)
            {
                Assert.That((await client.GetAccessControlPolicyAsync("policy/1", "channel/2", "team/3")).Id, Is.EqualTo("policy"));
            }
            else
            {
                await client.DeleteAccessControlPolicyAsync("policy/1", "team/3");
            }
        }

        [TestCase(null)]
        [TestCase(false)]
        [TestCase(true)]
        public async Task SearchesWithNativeCursorAndTriStateAutoAddAsync(bool? autoAdd)
        {
            using HttpClient http = ApiTestHttp.Create(async (request, token) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Post));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo("/chat/api/v4/access_control_policies/search"));
                using JsonDocument body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));
                JsonElement search = body.RootElement;
                Assert.Multiple(() =>
                {
                    Assert.That(search.GetProperty("auto_add").Deserialize<bool?>(), Is.EqualTo(autoAdd));
                    Assert.That(search.GetProperty("cursor").GetProperty("id").GetString(), Is.EqualTo("after"));
                    Assert.That(search.GetProperty("limit").GetInt32(), Is.EqualTo(5));
                    Assert.That(search.GetProperty("actions")[0].GetString(), Is.EqualTo("membership"));
                    Assert.That(search.GetProperty("ids")[0].GetString(), Is.EqualTo("policy-1"));
                    Assert.That(search.GetProperty("team_id").GetString(), Is.EqualTo("team-1"));
                    Assert.That(search.GetProperty("include_children").GetBoolean(), Is.True);
                });
                return ApiTestHttp.Json(HttpStatusCode.OK, """{"policies":[{"id":"policy-1"}],"total":1795000000000}""");
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            AccessControlPolicyPage page = await client.SearchAccessControlPoliciesAsync(new AccessControlPolicySearch
            {
                After = " after ",
                Limit = 5,
                AutoAdd = autoAdd,
                Actions = [" membership "],
                PolicyIds = ["policy-1"],
                TeamId = "team-1",
                IncludeChildren = true
            });
            Assert.That(page.Policies!.Single().Id, Is.EqualTo("policy-1"));
            Assert.That(page.Total, Is.EqualTo(1795000000000L));
        }

        [TestCase(true)]
        [TestCase(false)]
        public async Task AssignsOrUnassignsBothResourceTypesAsync(bool assign)
        {
            using HttpClient http = ApiTestHttp.Create(async (request, token) =>
            {
                Assert.That(request.Method, Is.EqualTo(assign ? HttpMethod.Post : HttpMethod.Delete));
                Assert.That(request.RequestUri!.AbsolutePath, Is.EqualTo("/chat/api/v4/access_control_policies/policy-1/"
                    + (assign ? "assign" : "unassign")));
                using JsonDocument body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));
                JsonElement requestBody = body.RootElement;
                Assert.Multiple(() =>
                {
                    Assert.That(requestBody.GetProperty("channel_ids")[0].GetString(), Is.EqualTo("channel-1"));
                    Assert.That(requestBody.GetProperty("team_ids")[0].GetString(), Is.EqualTo("target-team"));
                    Assert.That(requestBody.GetProperty("team_id").GetString(), Is.EqualTo("admin-team"));
                });
                return ApiTestHttp.Json(HttpStatusCode.OK, """{"status":"OK"}""");
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            await (assign
                ? client.AssignAccessControlPolicyAsync("policy-1", ["channel-1"], ["target-team"], " admin-team ")
                : client.UnassignAccessControlPolicyAsync("policy-1", ["channel-1"], ["target-team"], " admin-team "));
        }

        [Test]
        public async Task SetsAutoAddThroughBothNativeRoutesAsync()
        {
            using HttpClient http = ApiTestHttp.Create(async (request, token) =>
            {
                if (request.Method == HttpMethod.Get)
                {
                    Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo("/chat/api/v4/access_control_policies/policy-1/activate?active=false"));
                    Assert.That(request.Content, Is.Null);
                    return ApiTestHttp.Json(HttpStatusCode.OK, """{"status":"OK"}""");
                }
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Put));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo("/chat/api/v4/access_control_policies/activate"));
                using JsonDocument body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));
                JsonElement entries = body.RootElement.GetProperty("entries");
                Assert.Multiple(() =>
                {
                    Assert.That(entries[0].GetProperty("id").GetString(), Is.EqualTo("policy-1"));
                    Assert.That(entries[0].GetProperty("active").GetBoolean(), Is.False);
                    Assert.That(entries[1].GetProperty("id").GetString(), Is.EqualTo("policy-2"));
                    Assert.That(entries[1].GetProperty("active").GetBoolean(), Is.True);
                    Assert.That(body.RootElement.GetProperty("team_id").GetString(), Is.EqualTo("team-1"));
                });
                return ApiTestHttp.Json(HttpStatusCode.OK, """[{"id":"policy-1","active":false},{"id":"policy-2","active":true}]""");
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            await client.SetAccessControlPolicyAutoAddAsync("policy-1", false);
            IReadOnlyList<AccessControlPolicy> updated = await client.SetAccessControlPoliciesAutoAddAsync(
                new Dictionary<string, bool> { ["policy-1"] = false, ["policy-2"] = true }, "team-1");
            Assert.That(updated.Single(policy => policy.Id == "policy-2").Active, Is.True);
        }

        [Test]
        public async Task ListsAndSearchesAssignedChannelsWithNativeCountAsync()
        {
            using HttpClient http = ApiTestHttp.Create(async (request, token) =>
            {
                if (request.Method == HttpMethod.Get)
                {
                    Assert.That(request.RequestUri!.PathAndQuery,
                        Is.EqualTo("/chat/api/v4/access_control_policies/policy-1/resources/channels?limit=15&after=a%2Fb&team_id=admin"));
                }
                else
                {
                    Assert.That(request.Method, Is.EqualTo(HttpMethod.Post));
                    Assert.That(request.RequestUri!.PathAndQuery,
                        Is.EqualTo("/chat/api/v4/access_control_policies/policy-1/resources/channels/search?team_id=admin"));
                    using JsonDocument body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));
                    Assert.That(body.RootElement.GetProperty("term").GetString(), Is.EqualTo("search term"));
                    Assert.That(body.RootElement.GetProperty("team_ids")[0].GetString(), Is.EqualTo("target"));
                    Assert.That(body.RootElement.GetProperty("include_deleted").GetBoolean(), Is.True);
                }
                return ApiTestHttp.Json(HttpStatusCode.OK, """{"channels":[{"id":"channel-1","team_id":"target"}],"total_count":2}""");
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            ChannelListResponse page = await client.GetAccessControlPolicyChannelsAsync("policy-1", 15, "a/b", "admin");
            ChannelListResponse searched = await client.SearchAccessControlPolicyChannelsAsync("policy-1", "search term",
                ["target"], includeDeleted: true, adminTeamId: "admin");
            Assert.That(page.TotalCount, Is.EqualTo(2));
            Assert.That(searched.Channels.Single().Id, Is.EqualTo("channel-1"));
        }

        [Test]
        public async Task ReadsAttributesAndPolicyInheritanceAsync()
        {
            using HttpClient http = ApiTestHttp.Create((request, _) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Get));
                string json = request.RequestUri!.PathAndQuery switch
                {
                    "/chat/api/v4/channels/channel-1/access_control/attributes" => """{"Department":["Engineering"]}""",
                    "/chat/api/v4/teams/team-1/access_control/attributes" => """{}""",
                    "/chat/api/v4/teams/team-1/access_control/policy" =>
                        """{"policy":{"id":"team-1","imports":["parent-1"]},"enforced":true,"parent_policies":[{"id":"parent-1","name":"Parent"}]}""",
                    _ => throw new AssertionException("Unexpected access control route.")
                };
                return Task.FromResult(ApiTestHttp.Json(HttpStatusCode.OK, json));
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            Assert.That((await client.GetChannelAccessControlAttributesAsync("channel-1"))["Department"].Single(), Is.EqualTo("Engineering"));
            Assert.That(await client.GetTeamAccessControlAttributesAsync("team-1"), Is.Empty);
            TeamAccessControlPolicy policy = await client.GetTeamAccessControlPolicyAsync("team-1");
            Assert.Multiple(() =>
            {
                Assert.That(policy.Enforced, Is.True);
                Assert.That(policy.Policy!.Imports!.Single(), Is.EqualTo("parent-1"));
                Assert.That(policy.ParentPolicies!.Single().Name, Is.EqualTo("Parent"));
            });
        }
    }
}
