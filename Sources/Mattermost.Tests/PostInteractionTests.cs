using Mattermost.Enums;
using Mattermost.Models.Posts;
using System.Net;
using System.Text.Json;

namespace Mattermost.Tests
{
    public class PostInteractionTests
    {
        [TestCase(true)]
        [TestCase(false)]
        public async Task SendsBodylessAcknowledgementRequestAsync(bool add)
        {
            using HttpClient http = ApiTestHttp.Create((request, _) =>
            {
                Assert.That(request.RequestUri!.AbsolutePath, Is.EqualTo("/chat/api/v4/users/me/posts/post-1/ack"));
                Assert.That(request.Method, Is.EqualTo(add ? HttpMethod.Post : HttpMethod.Delete));
                Assert.That(request.Content, Is.Null);
                string json = add
                    ? """{"post_id":"post-1","user_id":"user-1","channel_id":"channel-1","acknowledged_at":1795000000000,"remote_id":"remote-1"}"""
                    : """{"status":"OK"}""";
                return Task.FromResult(ApiTestHttp.Json(HttpStatusCode.OK, json));
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            if (add)
            {
                PostAcknowledgement acknowledgement = await client.AcknowledgePostAsync(" me ", "post-1");
                Assert.Multiple(() =>
                {
                    Assert.That(acknowledgement.PostId, Is.EqualTo("post-1"));
                    Assert.That(acknowledgement.UserId, Is.EqualTo("user-1"));
                    Assert.That(acknowledgement.ChannelId, Is.EqualTo("channel-1"));
                    Assert.That(acknowledgement.AcknowledgedAt, Is.EqualTo(1795000000000L));
                    Assert.That(acknowledgement.RemoteId, Is.EqualTo("remote-1"));
                });
            }
            else
            {
                await client.RemovePostAcknowledgementAsync(" me ", "post-1");
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        public async Task SendsRevealOrBurnRequestAsync(bool reveal)
        {
            using HttpClient http = ApiTestHttp.Create((request, _) =>
            {
                Assert.That(request.RequestUri!.AbsolutePath,
                    Is.EqualTo(reveal ? "/chat/api/v4/posts/post-1/reveal" : "/chat/api/v4/posts/post-1/burn"));
                Assert.That(request.Method, Is.EqualTo(reveal ? HttpMethod.Get : HttpMethod.Delete));
                Assert.That(request.Content, Is.Null);
                string json = reveal
                    ? """{"id":"post-1","message":"revealed","last_reply_at":1795000000000,"props":{"test":true},"metadata":{"reactions":[]}}"""
                    : """{"status":"OK"}""";
                return Task.FromResult(ApiTestHttp.Json(HttpStatusCode.OK, json));
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            if (reveal)
            {
                RevealedPost post = await client.RevealBurnOnReadPostAsync("post-1");
                Assert.Multiple(() =>
                {
                    Assert.That(post.Id, Is.EqualTo("post-1"));
                    Assert.That(post.Text, Is.EqualTo("revealed"));
                    Assert.That(post.LastReplyAt, Is.EqualTo(1795000000000L));
                    Assert.That(post.RawProps["test"].GetBoolean(), Is.True);
                    Assert.That(post.Metadata!.Value.GetProperty("reactions").GetArrayLength(), Is.Zero);
                });
            }
            else
            {
                await client.BurnPostAsync("post-1");
            }
        }

        [Test]
        public async Task MovesThreadToUnescapedDestinationInBodyAsync()
        {
            using HttpClient http = ApiTestHttp.Create(async (request, token) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Post));
                Assert.That(request.RequestUri!.AbsolutePath, Is.EqualTo("/chat/api/v4/posts/post%2F1/move"));
                using JsonDocument body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));
                Assert.That(body.RootElement.GetProperty("channel_id").GetString(), Is.EqualTo("channel-1"));
                return ApiTestHttp.Json(HttpStatusCode.OK, """{"status":"OK"}""");
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            await client.MovePostThreadAsync(" post/1 ", " channel-1 ");
        }

        [TestCase(PostRewriteAction.Custom, "custom", true)]
        [TestCase(PostRewriteAction.Shorten, "shorten", false)]
        [TestCase(PostRewriteAction.Elaborate, "elaborate", false)]
        [TestCase(PostRewriteAction.ImproveWriting, "improve_writing", false)]
        [TestCase(PostRewriteAction.FixSpelling, "fix_spelling", false)]
        [TestCase(PostRewriteAction.Simplify, "simplify", false)]
        [TestCase(PostRewriteAction.Summarize, "summarize", false)]
        public async Task SendsNativeRewriteActionAndOptionsAsync(PostRewriteAction action, string nativeAction, bool includeOptions)
        {
            using HttpClient http = ApiTestHttp.Create(async (request, token) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Post));
                Assert.That(request.RequestUri!.AbsolutePath, Is.EqualTo("/chat/api/v4/posts/rewrite"));
                using JsonDocument body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));
                JsonElement json = body.RootElement;
                Assert.Multiple(() =>
                {
                    Assert.That(json.GetProperty("agent_id").GetString(), Is.EqualTo("agent-1"));
                    Assert.That(json.GetProperty("message").GetString(), Is.EqualTo("  original text  "));
                    Assert.That(json.GetProperty("action").GetString(), Is.EqualTo(nativeAction));
                    Assert.That(json.TryGetProperty("custom_prompt", out JsonElement prompt), Is.EqualTo(includeOptions));
                    Assert.That(json.TryGetProperty("root_id", out JsonElement root), Is.EqualTo(includeOptions));
                    if (includeOptions)
                    {
                        Assert.That(prompt.GetString(), Is.EqualTo("  instructions  "));
                        Assert.That(root.GetString(), Is.EqualTo("root-1"));
                    }
                });
                return ApiTestHttp.Json(HttpStatusCode.OK, """{"rewritten_text":"Rewritten text"}""");
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            string rewritten = await client.RewritePostAsync(" agent-1 ", "  original text  ", action,
                includeOptions ? "  instructions  " : null, includeOptions ? " root-1 " : null);
            Assert.That(rewritten, Is.EqualTo("Rewritten text"));
        }

        [Test]
        public async Task UnknownRewriteActionDoesNotSendRequestAsync()
        {
            using HttpClient http = ApiTestHttp.RejectRequests();
            using MattermostClient client = ApiTestHttp.Client(http);
            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
                client.RewritePostAsync("agent-1", "text", (PostRewriteAction)100));
        }

        [TestCase(true)]
        [TestCase(false)]
        public async Task PerformsPostActionWithOptionalRequestAsync(bool sendBody)
        {
            using HttpClient http = ApiTestHttp.Create(async (request, token) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Post));
                Assert.That(request.RequestUri!.AbsolutePath, Is.EqualTo("/chat/api/v4/posts/post-1/actions/select-project"));
                if (sendBody)
                {
                    using JsonDocument body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));
                    JsonElement json = body.RootElement;
                    Assert.Multiple(() =>
                    {
                        Assert.That(json.GetProperty("selected_option").GetString(), Is.EqualTo("alpha"));
                        Assert.That(json.GetProperty("cookie").GetString(), Is.EqualTo("opaque-value"));
                        Assert.That(json.GetProperty("integration_format").GetString(), Is.EqualTo("attachment"));
                        Assert.That(json.GetProperty("query").GetProperty("view").GetString(), Is.EqualTo("summary"));
                    });
                }
                else
                {
                    Assert.That(request.Content, Is.Null);
                }
                return ApiTestHttp.Json(HttpStatusCode.OK, """{"status":"OK","trigger_id":"trigger","goto_location":"https://example.com"}""");
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            PostActionRequest? payload = sendBody ? new PostActionRequest
            {
                SelectedOption = "alpha",
                Cookie = "opaque-value",
                IntegrationFormat = "attachment",
                Query = new Dictionary<string, string> { ["view"] = "summary" }
            } : null;
            PostActionResponse response = await client.PerformPostActionAsync("post-1", "select-project", payload);
            Assert.Multiple(() =>
            {
                Assert.That(response.Status, Is.EqualTo("OK"));
                Assert.That(response.TriggerId, Is.EqualTo("trigger"));
                Assert.That(response.GotoLocation, Is.EqualTo("https://example.com"));
            });
        }
    }
}
