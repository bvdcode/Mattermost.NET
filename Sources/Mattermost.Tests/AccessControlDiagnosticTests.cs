using Mattermost.Models.AccessControl;
using Mattermost.Models.PropertySystem;
using System.Net;
using System.Text.Json;

namespace Mattermost.Tests
{
    public class AccessControlDiagnosticTests
    {
        private const string expression = """ user.attributes.Department == "Engineering" """;

        [TestCase("null", 0)]
        [TestCase("[]", 0)]
        [TestCase("""[{"line":2,"column":3,"message":"Unexpected token"}]""", 1)]
        public async Task ReadsExpressionDiagnosticsWithoutConfusingThemWithServerErrorsAsync(string json, int count)
        {
            using HttpClient http = ApiTestHttp.Create(async (request, token) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Post));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo("/chat/api/v4/access_control_policies/cel/check"));
                using JsonDocument body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));
                AssertExpressionScope(body.RootElement);
                return ApiTestHttp.Json(HttpStatusCode.OK, json);
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            IReadOnlyList<AccessControlExpressionIssue> issues = await client.CheckAccessControlExpressionAsync(expression, "channel-1", "team-1");
            Assert.That(issues, Has.Count.EqualTo(count));
            if (count > 0)
            {
                Assert.That(issues.Single().Column, Is.EqualTo(3));
            }
        }

        [Test]
        public async Task TestsAnExpressionAndValidatesTheRequesterThroughDistinctRoutesAsync()
        {
            using HttpClient http = ApiTestHttp.Create(async (request, token) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Post));
                using JsonDocument body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));
                AssertExpressionScope(body.RootElement);
                switch (request.RequestUri!.PathAndQuery)
                {
                    case "/chat/api/v4/access_control_policies/cel/test":
                        Assert.That(body.RootElement.GetProperty("limit").GetInt32(), Is.EqualTo(6));
                        Assert.That(body.RootElement.GetProperty("after").GetString(), Is.EqualTo("previous"));
                        Assert.That(body.RootElement.GetProperty("term").GetString(), Is.EqualTo("case-sensitive"));
                        return ApiTestHttp.Json(HttpStatusCode.OK, """{"users":[{"id":"user-1"}],"total":1795000000000}""");
                    case "/chat/api/v4/access_control_policies/cel/validate_requester":
                        Assert.That(body.RootElement.TryGetProperty("limit", out _), Is.False);
                        return ApiTestHttp.Json(HttpStatusCode.OK, """{"requester_matches":false}""");
                    default:
                        throw new AssertionException("Unexpected CEL route.");
                }
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            AccessControlExpressionMatches matches = await client.TestAccessControlExpressionAsync(expression, 6, " previous ", "case-sensitive",
                "channel-1", "team-1");
            Assert.That(matches.Total, Is.EqualTo(1795000000000L));
            Assert.That(matches.Users!.Single().Id, Is.EqualTo("user-1"));
            Assert.That(await client.ValidateAccessControlExpressionForCurrentUserAsync(expression, "channel-1", "team-1"), Is.False);
        }

        [Test]
        public async Task ReadsAutocompleteAndVisualExpressionAsync()
        {
            using HttpClient http = ApiTestHttp.Create(async (request, token) =>
            {
                if (request.Method == HttpMethod.Get)
                {
                    Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo(
                        "/chat/api/v4/access_control_policies/cel/autocomplete/fields?limit=25&after=next%2Ffield&channelId=channel-1&team_id=team-1&include_resource_fields=true"));
                    return ApiTestHttp.Json(HttpStatusCode.OK, """[{"id":"field","name":"Department","type":"text"}]""");
                }
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Post));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo("/chat/api/v4/access_control_policies/cel/visual_ast"));
                using JsonDocument body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));
                AssertExpressionScope(body.RootElement);
                return ApiTestHttp.Json(HttpStatusCode.OK, """
                    {"conditions":[{"attribute":"user.attributes.Department","operator":"in","value":["Engineering"],"value_type":0,
                                    "attribute_type":"multiselect","has_masked_values":true}]}
                    """);
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            IReadOnlyList<PropertyField> fields = await client.GetAccessControlAutocompleteFieldsAsync(25, "next/field", "channel-1", "team-1",
                includeResourceFields: true);
            AccessControlVisualExpression visual = await client.GetAccessControlVisualExpressionAsync(expression, "channel-1", "team-1");
            AccessControlVisualCondition condition = visual.Conditions!.Single();
            Assert.Multiple(() =>
            {
                Assert.That(fields.Single().Name, Is.EqualTo("Department"));
                Assert.That(condition.Attribute, Is.EqualTo("user.attributes.Department"));
                Assert.That(condition.Value[0].GetString(), Is.EqualTo("Engineering"));
                Assert.That(condition.HasMaskedValues, Is.True);
            });
        }

        [Test]
        public async Task SimulatesDraftAndReadsNestedDecisionReasonsAsync()
        {
            using HttpClient http = ApiTestHttp.Create(async (request, token) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Post));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo("/chat/api/v4/access_control_policies/cel/simulate_users"));
                using JsonDocument body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));
                JsonElement json = body.RootElement;
                JsonElement user = json.GetProperty("users")[0];
                Assert.Multiple(() =>
                {
                    Assert.That(json.GetProperty("policy").GetProperty("rules")[0].GetProperty("expression").GetString(), Is.EqualTo(expression));
                    Assert.That(json.GetProperty("actions")[0].GetString(), Is.EqualTo("upload_file_attachment"));
                    Assert.That(json.GetProperty("rule_name").GetString(), Is.EqualTo("Files"));
                    Assert.That(json.GetProperty("channel_id").GetString(), Is.EqualTo("channel-1"));
                    Assert.That(json.GetProperty("team_id").GetString(), Is.EqualTo("team-1"));
                    Assert.That(json.GetProperty("evaluation_scope").GetString(), Is.EqualTo("this_rule"));
                    Assert.That(user.GetProperty("user_id").GetString(), Is.EqualTo("user-1"));
                    Assert.That(user.TryGetProperty("use_active_session", out _), Is.False);
                });
                return ApiTestHttp.Json(HttpStatusCode.OK, """
                    {"total":1,"results":[{"user":{"id":"user-1"},"decisions":{"upload_file_attachment":{"decision":false,
                       "blame":[{"source":"this_rule","outcome":"deny","rule_name":"Files","evaluation_tree":{"kind":"compare","outcome":"false"}}]}},
                       "sessions":[{"id":"session","device":"Desktop","last_active_at":1795000000000,
                          "decisions":{"upload_file_attachment":{"decision":false}}}],
                       "attributes":{"Department":"Support"}}]}
                    """);
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            AccessControlSimulationResult result = await client.SimulateAccessControlPolicyAsync(new AccessControlSimulationRequest
            {
                Policy = new AccessControlPolicy
                {
                    Type = "channel",
                    Rules = [new AccessControlPolicyRule { Expression = expression, Name = "Files", Actions = ["upload_file_attachment"] }]
                },
                RuleName = "Files",
                ChannelId = "channel-1",
                TeamId = "team-1",
                EvaluationScope = "this_rule",
                Actions = ["upload_file_attachment"],
                Users = [new AccessControlSimulationUser { UserId = "user-1" }]
            });
            AccessControlSimulationUserResult row = result.Results!.Single();
            AccessControlSimulationDecision decision = row.Decisions!["upload_file_attachment"];
            Assert.Multiple(() =>
            {
                Assert.That(result.Total, Is.EqualTo(1));
                Assert.That(row.User!.Id, Is.EqualTo("user-1"));
                Assert.That(row.Attributes!["Department"], Is.EqualTo("Support"));
                Assert.That(decision.Allowed, Is.False);
                Assert.That(decision.Contributions!.Single().Source, Is.EqualTo("this_rule"));
                Assert.That(decision.Contributions!.Single().EvaluationTree!.Value.GetProperty("kind").GetString(), Is.EqualTo("compare"));
                Assert.That(row.Sessions!.Single().LastActiveAt, Is.EqualTo(1795000000000L));
            });
        }

        [Test]
        public async Task ReadsAllowedAndDeniedActionsForCurrentUserAsync()
        {
            using HttpClient http = ApiTestHttp.Create(async (request, token) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Post));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo("/chat/api/v4/access_control/decisions/actions/search"));
                using JsonDocument body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));
                JsonElement json = body.RootElement;
                Assert.Multiple(() =>
                {
                    Assert.That(json.GetProperty("resource").GetProperty("id").GetString(), Is.EqualTo("channel-1"));
                    Assert.That(json.GetProperty("resource").GetProperty("type").GetString(), Is.EqualTo("channel"));
                    Assert.That(json.GetProperty("actions").GetArrayLength(), Is.EqualTo(2));
                    Assert.That(json.TryGetProperty("subject", out _), Is.False);
                });
                return ApiTestHttp.Json(HttpStatusCode.OK, """
                    {"resource":{"id":"channel-1","type":"channel"},
                     "results":[{"action":{"name":"upload_file_attachment"}}],
                     "decisions":{"upload_file_attachment":{"allowed":true,"evaluated":true},
                        "download_file_attachment":{"allowed":false,"evaluated":true,"reason":"denied"}}}
                    """);
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            AccessControlActionDecisions decision = await client.GetChannelAccessControlDecisionsAsync(" channel-1 ",
                ["upload_file_attachment", "download_file_attachment"]);
            Assert.Multiple(() =>
            {
                Assert.That(decision.ChannelId, Is.EqualTo("channel-1"));
                Assert.That(decision.AllowedActions.Single(), Is.EqualTo("upload_file_attachment"));
                Assert.That(decision.Decisions["download_file_attachment"].Allowed, Is.False);
                Assert.That(decision.Decisions["download_file_attachment"].Evaluated, Is.True);
            });
        }

        [Test]
        public async Task ReadsSessionAttributeManifestWithoutSessionAsync()
        {
            using HttpClient http = new HttpClient(new DelegateHttpMessageHandler((request, _) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Get));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo("/chat/api/v4/users/sessions/attributes/manifest"));
                Assert.That(request.Headers.Authorization, Is.Null);
                return Task.FromResult(ApiTestHttp.Json(HttpStatusCode.OK, """
                    [{"name":"metadata","type":"text","ttl_seconds":60,"grace_period_seconds":30,
                      "platforms":["desktop"],"display_name":"Metadata"}]
                    """));
            }));
            using MattermostClient client = ApiTestHttp.Client(http);
            SessionAttributeManifestEntry entry = (await client.GetSessionAttributesManifestAsync()).Single();
            Assert.That(entry.Platforms!.Single(), Is.EqualTo("desktop"));
            Assert.That(entry.TtlSeconds, Is.EqualTo(60));
            Assert.That(entry.GracePeriodSeconds, Is.EqualTo(30));
        }

        private static void AssertExpressionScope(JsonElement body)
        {
            Assert.Multiple(() =>
            {
                Assert.That(body.GetProperty("expression").GetString(), Is.EqualTo(expression));
                Assert.That(body.GetProperty("channelId").GetString(), Is.EqualTo("channel-1"));
                Assert.That(body.GetProperty("teamId").GetString(), Is.EqualTo("team-1"));
                Assert.That(body.TryGetProperty("channel_id", out _), Is.False);
            });
        }
    }
}
