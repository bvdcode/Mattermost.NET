using Mattermost.Enums;
using Mattermost.Exceptions;
using Mattermost.Models.Retention;
using System.Net;
using System.Text.Json;

namespace Mattermost.Tests
{
    [TestFixture]
    internal class RetentionPolicyTests
    {
        private const string Retention = "/chat/api/v4/data_retention";
        private const string PolicyPath = Retention + "/policies/policy%2F1";
        private const string Page = "?page=2&per_page=3";
        private const string NativePolicy = "{\"id\":\"policy/1\",\"display_name\":\"Retention\",\"post_duration\":-1,\"team_count\":2,\"channel_count\":3}";

        [TestCase("global", Retention + "/policy", "{\"message_deletion_enabled\":true,\"message_retention_cutoff\":4200000000000}")]
        [TestCase("list", Retention + "/policies" + Page, "{\"policies\":[" + NativePolicy + "],\"total_count\":8}")]
        [TestCase("count", Retention + "/policies_count", "{\"total_count\":4200000000000}")]
        [TestCase("policy", PolicyPath, NativePolicy)]
        [TestCase("teams", PolicyPath + "/teams" + Page, "{\"teams\":[{\"id\":\"team-1\",\"policy_id\":\"policy/1\"}],\"total_count\":2}")]
        [TestCase("channels", PolicyPath + "/channels" + Page,
            "{\"channels\":[{\"id\":\"channel-1\",\"team_name\":\"a-team\",\"policy_id\":\"policy/1\"}],\"total_count\":3}")]
        [TestCase("user-teams", "/chat/api/v4/users/user%2F1/data_retention/team_policies" + Page,
            "{\"policies\":[{\"team_id\":\"team-1\",\"post_duration\":-1}],\"total_count\":4}")]
        [TestCase("user-channels", "/chat/api/v4/users/user%2F1/data_retention/channel_policies" + Page,
            "{\"policies\":[{\"channel_id\":\"channel-1\",\"post_duration\":365}],\"total_count\":5}")]
        public async Task Reads_UseNativeRoutesAndEnvelopes(string operation, string path, string response)
        {
            using HttpClient http = ApiTestHttp.Create((request, _) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Get));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo(path));
                Assert.That(request.Content, Is.Null);
                return Task.FromResult(ApiTestHttp.Json(HttpStatusCode.OK, response));
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            IMattermostRetentionClient api = client;
            switch (operation)
            {
                case "global":
                    GlobalRetentionPolicy global = await api.GetGlobalRetentionPolicyAsync();
                    Assert.That(global.MessageDeletionEnabled, Is.True);
                    Assert.That(global.MessageRetentionCutoff, Is.EqualTo(4200000000000));
                    break;
                case "list":
                    RetentionPolicyPage<RetentionPolicy> policies = await api.GetRetentionPoliciesAsync(2, 3);
                    Assert.That(policies.TotalCount, Is.EqualTo(8));
                    Assert.That(policies.Policies.Single().TeamCount, Is.EqualTo(2));
                    break;
                case "count": Assert.That(await api.GetRetentionPoliciesCountAsync(), Is.EqualTo(4200000000000)); break;
                case "policy": Assert.That((await api.GetRetentionPolicyAsync(" policy/1 ")).PostDurationDays, Is.EqualTo(-1)); break;
                case "teams": Assert.That((await api.GetTeamsForRetentionPolicyAsync("policy/1", 2, 3)).Teams.Single().PolicyId, Is.EqualTo("policy/1")); break;
                case "channels":
                    RetentionPolicyChannels channels = await api.GetChannelsForRetentionPolicyAsync("policy/1", 2, 3);
                    Assert.That(channels.Channels.Single().TeamName, Is.EqualTo("a-team"));
                    Assert.That(channels.Channels.Single().PolicyId, Is.EqualTo("policy/1"));
                    Assert.That(channels.TotalCount, Is.EqualTo(3));
                    break;
                case "user-teams": Assert.That((await api.GetTeamRetentionPoliciesForUserAsync("user/1", 2, 3)).Policies.Single().TeamId, Is.EqualTo("team-1")); break;
                case "user-channels": Assert.That((await api.GetChannelRetentionPoliciesForUserAsync("user/1", 2, 3)).Policies.Single().ChannelId, Is.EqualTo("channel-1")); break;
                default: throw new ArgumentOutOfRangeException(nameof(operation));
            }
        }

        [TestCase("POST", Retention + "/policies")]
        [TestCase("PATCH", PolicyPath)]
        [TestCase("DELETE", PolicyPath)]
        public async Task PolicyWrites_DistinguishMissingAndEmptyAssignments(string method, string path)
        {
            using HttpClient http = ApiTestHttp.Create(async (request, token) =>
            {
                Assert.That(request.Method.Method, Is.EqualTo(method));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo(path));
                if (method == "DELETE")
                {
                    Assert.That(request.Content, Is.Null);
                    return ApiTestHttp.Json(HttpStatusCode.OK, "{\"status\":\"OK\"}");
                }
                using JsonDocument body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));
                JsonElement root = body.RootElement;
                if (method == "POST")
                {
                    Assert.That(root.GetProperty("display_name").GetString(), Is.EqualTo("Retention"));
                    Assert.That(root.GetProperty("post_duration").GetInt64(), Is.EqualTo(-1));
                    Assert.That(root.GetProperty("channel_ids")[0].GetString(), Is.EqualTo("channel-1"));
                    Assert.That(root.EnumerateObject().Count(), Is.EqualTo(3));
                }
                else
                {
                    Assert.That(root.GetProperty("team_ids").GetArrayLength(), Is.Zero);
                    Assert.That(root.EnumerateObject().Count(), Is.EqualTo(1));
                }
                return ApiTestHttp.Json(method == "POST" ? HttpStatusCode.Created : HttpStatusCode.OK, NativePolicy);
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            switch (method)
            {
                case "POST": Assert.That((await client.CreateRetentionPolicyAsync(" Retention ", -1,
                    channelIds: new[] { " channel-1 " })).Id, Is.EqualTo("policy/1")); break;
                case "PATCH": Assert.That((await client.PatchRetentionPolicyAsync("policy/1", teamIds: Array.Empty<string>())).ChannelCount,
                    Is.EqualTo(3)); break;
                case "DELETE": await client.DeleteRetentionPolicyAsync("policy/1"); break;
                default: throw new ArgumentOutOfRangeException(nameof(method));
            }
        }

        [TestCase("teams", true, "POST")]
        [TestCase("teams", false, "DELETE")]
        [TestCase("channels", true, "POST")]
        [TestCase("channels", false, "DELETE")]
        public async Task ChangeAssignments_SendsRawIdentifierArrays(string scope, bool add, string method)
        {
            using HttpClient http = ApiTestHttp.Create(async (request, token) =>
            {
                Assert.That(request.Method.Method, Is.EqualTo(method));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo(PolicyPath + "/" + scope));
                Assert.That(await request.Content!.ReadAsStringAsync(token), Is.EqualTo("[\"first\",\"second\"]"));
                return ApiTestHttp.Json(HttpStatusCode.OK, "{\"status\":\"OK\"}");
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            string[] ids = { " first ", "second" };
            if (scope == "teams")
            {
                if (add) { await client.AddTeamsToRetentionPolicyAsync("policy/1", ids); }
                else { await client.RemoveTeamsFromRetentionPolicyAsync("policy/1", ids); }
            }
            else if (add) { await client.AddChannelsToRetentionPolicyAsync("policy/1", ids); }
            else { await client.RemoveChannelsFromRetentionPolicyAsync("policy/1", ids); }
        }

        [TestCase(false, "/teams/search")]
        [TestCase(true, "/channels/search")]
        public async Task Search_UsesNativePostFiltersAndReadsPolicyId(bool channels, string suffix)
        {
            using HttpClient http = ApiTestHttp.Create(async (request, token) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Post));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo(PolicyPath + suffix));
                using JsonDocument body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));
                Assert.That(body.RootElement.GetProperty("term").GetString(), Is.EqualTo("search"));
                if (channels)
                {
                    Assert.That(body.RootElement.GetProperty("private").GetBoolean(), Is.True);
                    Assert.That(body.RootElement.GetProperty("include_deleted").GetBoolean(), Is.True);
                    Assert.That(body.RootElement.GetProperty("deleted").GetBoolean(), Is.False);
                    Assert.That(body.RootElement.GetProperty("team_ids")[0].GetString(), Is.EqualTo("team-1"));
                }
                return ApiTestHttp.Json(HttpStatusCode.OK, "[{\"id\":\"resource-1\",\"policy_id\":\"policy/1\"}]");
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            if (channels)
            {
                IList<RetentionPolicyChannel> result = await client.SearchChannelsForRetentionPolicyAsync("policy/1", " search ",
                    new[] { " team-1 " }, ChannelType.Private, includeDeleted: true);
                Assert.That(result.Single().PolicyId, Is.EqualTo("policy/1"));
            }
            else { Assert.That((await client.SearchTeamsForRetentionPolicyAsync("policy/1", "search")).Single().PolicyId, Is.EqualTo("policy/1")); }
        }

        [Test]
        public async Task Reads_KeepServerLicenseError()
        {
            using HttpClient http = ApiTestHttp.Create((_, _) => Task.FromResult(ApiTestHttp.Json(HttpStatusCode.NotImplemented,
                "{\"message\":\"Retention license required.\"}")));
            using MattermostClient client = ApiTestHttp.Client(http);
            MattermostClientException? error = await Assert.ThrowsAsync<MattermostClientException>(() => client.GetGlobalRetentionPolicyAsync());
            Assert.That(error!.StatusCode, Is.EqualTo(HttpStatusCode.NotImplemented));
            Assert.That(error.Message, Is.EqualTo("Retention license required."));
        }
    }
}
