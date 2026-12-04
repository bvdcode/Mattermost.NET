using Mattermost.Models.ContentFlagging;
using Mattermost.Models.PropertySystem;
using Mattermost.Models.Users;
using System.Net;
using System.Text.Json;

namespace Mattermost.Tests
{
    public class ContentFlaggingTests
    {
        [Test]
        public async Task ReadsAndReplacesNativeConfigurationAsync()
        {
            const string native = """
                {"EnableContentFlagging":false,
                 "NotificationSettings":{"EventTargetMapping":{"flagged":["reviewers"]}},
                 "AdditionalSettings":{"Reasons":["Review"],"ReviewerCommentRequired":false},
                 "ReviewerSettings":{"CommonReviewers":false,"CommonReviewerIds":[],
                    "TeamReviewersSetting":{"team":{"Enabled":true,"ReviewerIds":["reviewer"]}}}}
                """;
            using HttpClient http = ApiTestHttp.Create(async (request, token) =>
            {
                Assert.That(request.RequestUri!.AbsolutePath, Is.EqualTo("/chat/api/v4/content_flagging/config"));
                if (request.Method == HttpMethod.Get)
                {
                    Assert.That(request.Content, Is.Null);
                    return ApiTestHttp.Json(HttpStatusCode.OK, native);
                }
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Put));
                using JsonDocument document = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));
                JsonElement body = document.RootElement;
                JsonElement reviewers = body.GetProperty("ReviewerSettings");
                Assert.Multiple(() =>
                {
                    Assert.That(body.GetProperty("EnableContentFlagging").GetBoolean(), Is.True);
                    Assert.That(body.GetProperty("AdditionalSettings").GetProperty("ReviewerCommentRequired").GetBoolean(), Is.False);
                    Assert.That(body.GetProperty("NotificationSettings").GetProperty("EventTargetMapping").GetProperty("flagged")[0].GetString(),
                        Is.EqualTo("reviewers"));
                    Assert.That(reviewers.GetProperty("CommonReviewerIds").GetArrayLength(), Is.Zero);
                    Assert.That(reviewers.GetProperty("TeamReviewersSetting").GetProperty("team").GetProperty("ReviewerIds")[0].GetString(),
                        Is.EqualTo("reviewer"));
                    Assert.That(body.TryGetProperty("enable_content_flagging", out _), Is.False);
                });
                return ApiTestHttp.Json(HttpStatusCode.OK, """{"status":"OK"}""");
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            ContentFlaggingConfig config = await client.GetContentFlaggingConfigAsync();
            Assert.Multiple(() =>
            {
                Assert.That(config.EnableContentFlagging, Is.False);
                Assert.That(config.AdditionalSettings!.Reasons, Is.EqualTo(new[] { "Review" }));
                Assert.That(config.ReviewerSettings!.TeamReviewersSetting!["team"].Enabled, Is.True);
            });
            config.EnableContentFlagging = true;
            await client.UpdateContentFlaggingConfigAsync(config);
        }

        [TestCase(null, "", null)]
        [TestCase(" team/one ", "?team_id=team%2Fone", true)]
        public async Task ReadsReportingOptionsWithOptionalReviewerScopeAsync(string? teamId, string query, bool? notifyReporter)
        {
            using HttpClient http = ApiTestHttp.Create((request, _) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Get));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo("/chat/api/v4/content_flagging/flag/config" + query));
                Assert.That(request.Content, Is.Null);
                return Task.FromResult(ApiTestHttp.Json(HttpStatusCode.OK, teamId is null
                    ? """{"reasons":["Review"],"reporter_comment_required":true,"reviewer_comment_required":false}"""
                    : """{"reasons":["Review"],"reporter_comment_required":true,"reviewer_comment_required":false,"notify_reporter_on_removal":true}"""));
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            ContentFlaggingReportingOptions options = await client.GetContentFlaggingReportingOptionsAsync(teamId);
            Assert.Multiple(() =>
            {
                Assert.That(options.Reasons, Is.EqualTo(new[] { "Review" }));
                Assert.That(options.ReporterCommentRequired, Is.True);
                Assert.That(options.ReviewerCommentRequired, Is.False);
                Assert.That(options.NotifyReporterOnRemoval, Is.EqualTo(notifyReporter));
            });
        }

        [TestCase(true)]
        [TestCase(false)]
        public async Task ReadsTeamStatusWithoutConfusingFalseWithErrorAsync(bool enabled)
        {
            using HttpClient http = ApiTestHttp.Create((request, _) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Get));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo("/chat/api/v4/content_flagging/team/team-1/status"));
                return Task.FromResult(ApiTestHttp.Json(HttpStatusCode.OK, JsonSerializer.Serialize(new { enabled })));
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            Assert.That(await client.GetTeamContentFlaggingEnabledAsync(" team-1 "), Is.EqualTo(enabled));
        }

        [Test]
        public async Task SearchesReviewersUsingEncodedQueryAsync()
        {
            using HttpClient http = ApiTestHttp.Create((request, _) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Get));
                Assert.That(request.RequestUri!.PathAndQuery,
                    Is.EqualTo("/chat/api/v4/content_flagging/team/team-1/reviewers/search?term=a%20%2B%20b%26c"));
                Assert.That(request.Content, Is.Null);
                return Task.FromResult(ApiTestHttp.Json(HttpStatusCode.OK, """[{"id":"reviewer","username":"reviewer"}]"""));
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            IReadOnlyList<User> reviewers = await client.SearchContentReviewersAsync("team-1", " a + b&c ");
            Assert.That(reviewers.Single().Id, Is.EqualTo("reviewer"));
        }

        [Test]
        public async Task ReadsNativeMapPostAndFieldValuesAsync()
        {
            using HttpClient http = ApiTestHttp.Create((request, _) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Get));
                string json = request.RequestUri!.AbsolutePath switch
                {
                    "/chat/api/v4/content_flagging/fields" => """{"status":{"id":"field-status","name":"status","type":"select"}}""",
                    "/chat/api/v4/content_flagging/post/post-1" =>
                        """{"id":"post-1","message":"Flagged text","last_reply_at":1795000000000,"metadata":{"priority":{"priority":"urgent"}}}""",
                    "/chat/api/v4/content_flagging/post/post-1/field_values" =>
                        """[{"id":"value-1","field_id":"field-status","target_id":"post-1","value":"pending"}]""",
                    _ => throw new AssertionException("Unexpected content flagging request.")
                };
                return Task.FromResult(ApiTestHttp.Json(HttpStatusCode.OK, json));
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            IReadOnlyDictionary<string, PropertyField> fields = await client.GetContentFlaggingFieldsAsync();
            FlaggedPost post = await client.GetFlaggedPostAsync("post-1");
            IReadOnlyList<PropertyValue> values = await client.GetFlaggedPostFieldValuesAsync("post-1");
            Assert.Multiple(() =>
            {
                Assert.That(fields["status"].Id, Is.EqualTo("field-status"));
                Assert.That(post.Text, Is.EqualTo("Flagged text"));
                Assert.That(post.LastReplyAt, Is.EqualTo(1795000000000L));
                Assert.That(post.Metadata!.Value.GetProperty("priority").GetProperty("priority").GetString(), Is.EqualTo("urgent"));
                Assert.That(values.Single().FieldId, Is.EqualTo("field-status"));
                Assert.That(values.Single().Value.GetString(), Is.EqualTo("pending"));
            });
        }

        [TestCase("flag", " original comment ", "POST")]
        [TestCase("keep", null, "PUT")]
        [TestCase("remove", "", "PUT")]
        public async Task SendsDecisionBodyWithCorrectMethodAsync(string operation, string? comment, string verb)
        {
            using HttpClient http = ApiTestHttp.Create(async (request, token) =>
            {
                Assert.That(request.Method.Method, Is.EqualTo(verb));
                Assert.That(request.RequestUri!.AbsolutePath, Is.EqualTo("/chat/api/v4/content_flagging/post/post%2F1/" + operation));
                using JsonDocument document = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));
                JsonElement json = document.RootElement;
                Assert.Multiple(() =>
                {
                    Assert.That(json.TryGetProperty("comment", out JsonElement value), Is.EqualTo(comment is not null));
                    if (comment is not null)
                    {
                        Assert.That(value.GetString(), Is.EqualTo(comment));
                    }
                    Assert.That(json.TryGetProperty("reason", out JsonElement reason), Is.EqualTo(operation == "flag"));
                    if (operation == "flag")
                    {
                        Assert.That(reason.GetString(), Is.EqualTo("Configured reason"));
                    }
                });
                return ApiTestHttp.Json(HttpStatusCode.OK, """{"status":"OK"}""");
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            await (operation switch
            {
                "flag" => client.FlagPostAsync("post/1", "Configured reason", comment),
                "keep" => client.KeepFlaggedPostAsync("post/1", comment),
                "remove" => client.RemoveFlaggedPostAsync("post/1", comment),
                _ => throw new AssertionException("Unexpected decision.")
            });
        }

        [Test]
        public async Task AssignsReviewerWithoutSendingBodyAsync()
        {
            using HttpClient http = ApiTestHttp.Create((request, _) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Post));
                Assert.That(request.RequestUri!.AbsolutePath, Is.EqualTo("/chat/api/v4/content_flagging/post/post-1/assign/reviewer-1"));
                Assert.That(request.Content, Is.Null);
                return Task.FromResult(ApiTestHttp.Json(HttpStatusCode.OK, """{"status":"OK"}"""));
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            await client.AssignFlaggedPostReviewerAsync("post-1", "reviewer-1");
        }
    }
}
