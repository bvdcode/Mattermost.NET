using Mattermost.Exceptions;
using Mattermost.Models.Posts;
using System.Net;
using System.Text.Json;

namespace Mattermost.Tests
{
    [TestFixture]
    internal class ScheduledPostTests
    {
        private const string NativePost = "{\"id\":\"post/1\",\"channel_id\":\"channel-1\",\"root_id\":\"root-1\",\"user_id\":\"user-1\","
            + "\"scheduled_at\":4123456789123,\"create_at\":4123456789000,\"update_at\":4123456789001,\"processed_at\":0,\"message\":\" scheduled text \","
            + "\"repeat_type\":\"weekly\",\"repeat_timezone\":\"America/Los_Angeles\",\"error_code\":\"\",\"file_ids\":[],"
            + "\"metadata\":{\"files\":[]},\"props\":{\"nested\":{\"number\":42}},\"priority\":{\"requested_ack\":true}}";

        [TestCase(false, null)]
        [TestCase(false, "weekly")]
        [TestCase(true, null)]
        [TestCase(true, "weekly")]
        [TestCase(true, "")]
        public async Task Writes_SendNativeFieldsAndDistinguishOmittedAndClearedRecurrence(bool update, string? repeatType)
        {
            ScheduledPost post = JsonSerializer.Deserialize<ScheduledPost>(NativePost)!;
            post.Id = " post/1 ";
            post.ChannelId = " channel-1 ";
            post.RepeatType = repeatType;
            post.RepeatTimezone = repeatType == "weekly" ? "America/Los_Angeles" : null;
            using HttpClient http = ApiTestHttp.Create(async (request, token) =>
            {
                Assert.That(request.Method, Is.EqualTo(update ? HttpMethod.Put : HttpMethod.Post));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo("/chat/api/v4/posts/schedule" + (update ? "/post%2F1" : "")));
                using JsonDocument document = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));
                JsonElement body = document.RootElement;
                Assert.That(body.GetProperty("channel_id").GetString(), Is.EqualTo("channel-1"));
                Assert.That(body.GetProperty("root_id").GetString(), Is.EqualTo("root-1"));
                Assert.That(body.GetProperty("message").GetString(), Is.EqualTo(post.Text));
                Assert.That(body.GetProperty("scheduled_at").GetInt64(), Is.EqualTo(post.ScheduledAt));
                Assert.That(body.GetProperty("props").GetProperty("nested").GetProperty("number").GetInt32(), Is.EqualTo(42));
                Assert.That(body.GetProperty("priority").GetProperty("requested_ack").GetBoolean(), Is.True);
                Assert.That(body.GetProperty("file_ids").GetArrayLength(), Is.Zero);
                Assert.That(body.TryGetProperty("repeat_type", out JsonElement recurrence), Is.EqualTo(repeatType is not null));
                Assert.That(body.TryGetProperty("repeat_timezone", out JsonElement zone), Is.EqualTo(repeatType is not null));
                if (repeatType is not null)
                {
                    Assert.That(recurrence.GetString(), Is.EqualTo(repeatType));
                    Assert.That(zone.GetString(), Is.EqualTo(post.RepeatTimezone ?? ""));
                }
                Assert.That(body.TryGetProperty("id", out JsonElement id), Is.EqualTo(update));
                Assert.That(body.TryGetProperty("create_at", out JsonElement createdAt), Is.EqualTo(update));
                Assert.That(body.TryGetProperty("user_id", out JsonElement userId), Is.EqualTo(update));
                if (update)
                {
                    Assert.That(id.GetString(), Is.EqualTo("post/1"));
                    Assert.That(createdAt.GetInt64(), Is.EqualTo(post.CreatedAt));
                    Assert.That(userId.GetString(), Is.EqualTo(post.UserId));
                }
                Assert.That(body.EnumerateObject().Count(), Is.EqualTo(8 + (update ? 3 : 0) + (repeatType is null ? 0 : 2)));
                return ApiTestHttp.Json(HttpStatusCode.Created, NativePost);
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            ScheduledPost result = update ? await client.UpdateScheduledPostAsync(post) : await client.CreateScheduledPostAsync(post);
            Assert.That(result.ScheduledAt, Is.EqualTo(4123456789123));
            Assert.That(result.Id, Is.EqualTo("post/1"));
            Assert.That(result.RepeatTimezone, Is.EqualTo("America/Los_Angeles"));
            Assert.That(result.Metadata, Does.ContainKey("files"));
            Assert.That(post.Id, Is.EqualTo(" post/1 "));
        }

        [TestCase(false, "")]
        [TestCase(true, "?includeDirectChannels=true")]
        public async Task List_PreservesTeamAndDirectMessageBuckets(bool includeDirect, string query)
        {
            using HttpClient http = ApiTestHttp.Create((request, _) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Get));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo("/chat/api/v4/posts/scheduled/team/team%2F1" + query));
                Assert.That(request.Content, Is.Null);
                string direct = includeDirect ? ",\"directChannels\":[]" : "";
                return Task.FromResult(ApiTestHttp.Json(HttpStatusCode.OK, "{\"team/1\":[" + NativePost + "]" + direct + "}"));
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            IDictionary<string, IList<ScheduledPost>> result = await client.GetTeamScheduledPostsAsync(" team/1 ", includeDirect);
            Assert.That(result["team/1"].Single().Id, Is.EqualTo("post/1"));
            Assert.That(result.ContainsKey("directChannels"), Is.EqualTo(includeDirect));
            if (includeDirect) { Assert.That(result["directChannels"], Is.Empty); }
        }

        [Test]
        public async Task Delete_ReturnsTheDeletedPost()
        {
            using HttpClient http = ApiTestHttp.Create((request, _) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Delete));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo("/chat/api/v4/posts/schedule/post%2F1"));
                Assert.That(request.Content, Is.Null);
                return Task.FromResult(ApiTestHttp.Json(HttpStatusCode.Created, NativePost));
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            Assert.That((await client.DeleteScheduledPostAsync("post/1")).Id, Is.EqualTo("post/1"));
        }

        [Test]
        public async Task Update_RejectsMissingOriginalCreationTimeBeforeSending()
        {
            ScheduledPost post = JsonSerializer.Deserialize<ScheduledPost>(NativePost)!;
            post.CreatedAt = 0;
            using HttpClient http = ApiTestHttp.RejectRequests();
            using MattermostClient client = ApiTestHttp.Client(http);
            ArgumentException? error = await Assert.ThrowsAsync<ArgumentException>(() => client.UpdateScheduledPostAsync(post));
            Assert.That(error!.ParamName, Is.EqualTo("post"));
        }

        [Test]
        public async Task List_PropagatesServerFeatureErrors()
        {
            using HttpClient http = ApiTestHttp.Create((_, _) => Task.FromResult(ApiTestHttp.Json(HttpStatusCode.BadRequest,
                "{\"id\":\"api.scheduled_posts.license_error\",\"message\":\"License required\"}")));
            using MattermostClient client = ApiTestHttp.Client(http);
            MattermostClientException? error = await Assert.ThrowsAsync<MattermostClientException>(() => client.GetTeamScheduledPostsAsync("team-1"));
            Assert.That(error!.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
            Assert.That(error.Message, Is.EqualTo("License required"));
        }
    }
}
