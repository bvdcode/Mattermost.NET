using Mattermost.Models.Recaps;
using System.Net;
using System.Text.Json;

namespace Mattermost.Tests
{
    public class RecapTests
    {
        [Test]
        public async Task CreatesRecapAndReadsTheQueuedStateAsync()
        {
            using HttpClient http = ApiTestHttp.Create(async (request, token) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Post));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo("/chat/api/v4/recaps"));
                using JsonDocument body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));
                JsonElement json = body.RootElement;
                Assert.Multiple(() =>
                {
                    Assert.That(json.GetProperty("title").GetString(), Is.EqualTo("Team recap"));
                    Assert.That(json.GetProperty("channel_ids").Deserialize<string[]>(), Is.EqualTo(new[] { "channel-1", "channel-2" }));
                    Assert.That(json.GetProperty("agent_id").GetString(), Is.EqualTo("agent-1"));
                    Assert.That(json.TryGetProperty("bot_id", out _), Is.False);
                });
                return ApiTestHttp.Json(HttpStatusCode.Created, """{"id":"recap-1","status":"pending","bot_id":"bot-1"}""");
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            Recap recap = await client.CreateRecapAsync("Team recap", [" channel-1 ", "channel-2"], " agent-1 ");
            Assert.Multiple(() =>
            {
                Assert.That(recap.Id, Is.EqualTo("recap-1"));
                Assert.That(recap.Status, Is.EqualTo("pending"));
                Assert.That(recap.BotId, Is.EqualTo("bot-1"));
            });
        }

        [Test]
        public async Task ListsRecapsWithPaginationAndReadsLimitsAsync()
        {
            using HttpClient http = ApiTestHttp.Create((request, _) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Get));
                Assert.That(request.Content, Is.Null);
                string body = request.RequestUri!.PathAndQuery switch
                {
                    "/chat/api/v4/recaps?page=2&per_page=25" => """[{"id":"recap-1","viewed_at":1795000000000}]""",
                    "/chat/api/v4/recaps/limit_status" => """
                        {"effective_limits":{"max_recaps_per_day":10,"max_channels_per_recap":-1,"source":"group","source_id":"group-1"},
                         "daily":{"used":3,"limit":10,"reset_at":1795000000000},
                         "cooldown":{"is_active":true,"available_at":1795000004321,"retry_after_seconds":60}}
                        """,
                    _ => throw new AssertionException("Unexpected recap request.")
                };
                return Task.FromResult(ApiTestHttp.Json(HttpStatusCode.OK, body));
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            IReadOnlyList<Recap> items = await client.GetRecapsAsync(2, 25);
            RecapLimitStatus limits = await client.GetRecapLimitStatusAsync();
            Assert.Multiple(() =>
            {
                Assert.That(items.Single().ViewedAt, Is.EqualTo(1795000000000L));
                Assert.That(limits.EffectiveLimits.MaxRecapsPerDay, Is.EqualTo(10));
                Assert.That(limits.EffectiveLimits.MaxChannelsPerRecap, Is.EqualTo(-1));
                Assert.That(limits.EffectiveLimits.SourceId, Is.EqualTo("group-1"));
                Assert.That(limits.Daily.Used, Is.EqualTo(3));
                Assert.That(limits.Daily.ResetAt, Is.EqualTo(1795000000000L));
                Assert.That(limits.Cooldown.IsActive, Is.True);
                Assert.That(limits.Cooldown.AvailableAt, Is.EqualTo(1795000004321L));
                Assert.That(limits.Cooldown.RetryAfterSeconds, Is.EqualTo(60));
            });
        }

        [TestCase("", "GET")]
        [TestCase("/read", "POST")]
        [TestCase("/regenerate", "POST")]
        [TestCase("/delete", "DELETE")]
        public async Task SendsBodylessRecapOperationsAndReadsTheirNativeResultsAsync(string action, string method)
        {
            using HttpClient http = ApiTestHttp.Create((request, _) =>
            {
                Assert.That(request.Method.Method, Is.EqualTo(method));
                string suffix = action == "/delete" ? "" : action;
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo("/chat/api/v4/recaps/recap%2F1" + suffix));
                Assert.That(request.Content, Is.Null);
                string json = action == "/delete" ? """{"status":"OK"}""" : """
                    {"id":"recap-1","scheduled_recap_id":"schedule","status":"completed","read_at":1795000000000,
                     "total_message_count":2,"channels":[{"id":"result","channel_id":"channel","highlights":["Decision"],
                         "action_items":["Follow up"],"source_post_ids":["post"]}]}
                    """;
                return Task.FromResult(ApiTestHttp.Json(HttpStatusCode.OK, json));
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            if (action == "/delete")
            {
                await client.DeleteRecapAsync(" recap/1 ");
                return;
            }
            Recap recap = await (action switch
            {
                "" => client.GetRecapAsync(" recap/1 "),
                "/read" => client.MarkRecapAsReadAsync(" recap/1 "),
                "/regenerate" => client.RegenerateRecapAsync(" recap/1 "),
                _ => throw new AssertionException("Unexpected recap operation.")
            });
            Assert.Multiple(() =>
            {
                Assert.That(recap.ScheduledRecapId, Is.EqualTo("schedule"));
                Assert.That(recap.ReadAt, Is.EqualTo(1795000000000L));
                Assert.That(recap.TotalMessageCount, Is.EqualTo(2));
                Assert.That(recap.Channels!.Single().ActionItems!.Single(), Is.EqualTo("Follow up"));
                Assert.That(recap.Channels!.Single().SourcePostIds!.Single(), Is.EqualTo("post"));
            });
        }

        [TestCase("""{"recap_ids":["updated"]}""", 1)]
        [TestCase("""{"recap_ids":null}""", 0)]
        public async Task MarksFinishedRecapsAsViewedAndReadsUpdatedIdsAsync(string body, int count)
        {
            using HttpClient http = ApiTestHttp.Create((request, _) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Post));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo("/chat/api/v4/recaps/mark_viewed"));
                Assert.That(request.Content, Is.Null);
                return Task.FromResult(ApiTestHttp.Json(HttpStatusCode.OK, body));
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            IReadOnlyList<string> ids = await client.MarkRecapsAsViewedAsync();
            Assert.That(ids, Has.Count.EqualTo(count));
            if (count > 0)
            {
                Assert.That(ids.Single(), Is.EqualTo("updated"));
            }
        }
    }
}
