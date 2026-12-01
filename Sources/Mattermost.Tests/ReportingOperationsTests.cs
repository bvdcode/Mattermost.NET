using Mattermost.Enums;
using Mattermost.Exceptions;
using Mattermost.Models.Posts;
using System.Net;
using System.Text.Json;

namespace Mattermost.Tests
{
    [TestFixture]
    internal class ReportingOperationsTests
    {
        private const string Root = "/chat/api/v4";
        private const string OpaqueCursor = "YWJj+/==";

        [Test]
        public async Task PostReport_UsesServerArrayOrderAndReturnsOpaqueCursor()
        {
            using HttpClient http = ApiTestHttp.Create(async (request, _) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Post));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo(Root + "/reports/posts"));
                using JsonDocument json = JsonDocument.Parse(await request.Content!.ReadAsStringAsync());
                JsonElement body = json.RootElement;
                Assert.That(body.GetProperty("channel_id").GetString(), Is.EqualTo("channel-1"));
                Assert.That(body.GetProperty("cursor").GetString(), Is.Empty);
                Assert.That(body.GetProperty("per_page").GetInt32(), Is.EqualTo(10));
                Assert.That(body.GetProperty("start_time").GetInt64(), Is.EqualTo(4200000000000L));
                Assert.That(body.GetProperty("time_field").GetString(), Is.EqualTo("update_at"));
                Assert.That(body.GetProperty("sort_direction").GetString(), Is.EqualTo("desc"));
                Assert.That(body.GetProperty("include_deleted").GetBoolean(), Is.True);
                Assert.That(body.GetProperty("exclude_system_posts").GetBoolean(), Is.True);
                Assert.That(body.GetProperty("include_metadata").GetBoolean(), Is.True);
                return ApiTestHttp.Json(HttpStatusCode.OK,
                    "{\"posts\":[{\"id\":\"post-b\",\"last_reply_at\":4200000000001,\"metadata\":{\"priority\":{\"priority\":\"important\"}}," +
                    "\"source\":\"fixture\"},{\"id\":\"post-a\"}],\"next_cursor\":{\"cursor\":\"" + OpaqueCursor + "\"}}");
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            PostReportPage result = await client.GetPostReportAsync(" channel-1 ", perPage: 10, startTime: 4200000000000,
                timeField: PostReportTimeField.UpdatedAt, descending: true, includeDeleted: true, excludeSystemPosts: true, includeMetadata: true);
            Assert.That(result.Posts.Select(post => post.Id), Is.EqualTo(new[] { "post-b", "post-a" }));
            Assert.That(result.NextCursor, Is.EqualTo(OpaqueCursor));
            PostSnapshot snapshot = result.Posts[0];
            Assert.That(snapshot.LastReplyAt, Is.EqualTo(4200000000001L));
            Assert.That(snapshot, Is.Not.InstanceOf<Post>());
            Assert.That(result.Posts[0].Metadata!.Value.GetProperty("priority").GetProperty("priority").GetString(), Is.EqualTo("important"));
            Assert.That(result.Posts[0].AdditionalData!["source"].GetString(), Is.EqualTo("fixture"));
        }

        [TestCase("{\"posts\":[]}")]
        [TestCase("{\"posts\":null,\"next_cursor\":null}")]
        public async Task PostReport_NextPageKeepsChannelAndCursorUnmodified(string response)
        {
            using HttpClient http = ApiTestHttp.Create(async (request, _) =>
            {
                using JsonDocument json = JsonDocument.Parse(await request.Content!.ReadAsStringAsync());
                Assert.That(json.RootElement.GetProperty("channel_id").GetString(), Is.EqualTo("channel-1"));
                Assert.That(json.RootElement.GetProperty("cursor").GetString(), Is.EqualTo(OpaqueCursor));
                return ApiTestHttp.Json(HttpStatusCode.OK, response);
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            PostReportPage result = await client.GetPostReportAsync("channel-1", cursor: OpaqueCursor);
            Assert.That(result.Posts, Is.Empty);
            Assert.That(result.NextCursor, Is.Null);
        }

        [Test]
        public async Task UserReportExport_PostsQueryFiltersWithoutABody()
        {
            using HttpClient http = ApiTestHttp.Create((request, _) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Post));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo(Root + "/reports/users/export?has_no_team=false&hide_active=false" +
                    "&hide_inactive=true&team_filter=team-1&role_filter=system_guest&search_term=Dev%20%26%20Ops&guest_filter=all&date_range=previous_month"));
                Assert.That(request.Content, Is.Null);
                return Task.FromResult(ApiTestHttp.Json(HttpStatusCode.OK, "{\"status\":\"OK\"}"));
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            await client.StartUserReportExportAsync(dateRange: UserReportDateRange.PreviousMonth, teamId: " team-1 ", role: "system_guest",
                hideInactive: true, searchTerm: "Dev & Ops", guestFilter: UserReportGuestFilter.AllGuests);
        }

        [Test]
        public async Task DownloadJobResults_ReturnsZipBytes()
        {
            byte[] bytes = [80, 75, 3, 4];
            using HttpClient http = ApiTestHttp.Create((request, _) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Get));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo(Root + "/jobs/job%2B1/download"));
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(bytes) });
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            Assert.That(await client.DownloadJobResultsAsync(" job+1 "), Is.EqualTo(bytes));
        }

        [Test]
        public async Task DownloadJobResults_PreservesServerDownloadGate()
        {
            const string body = "{\"id\":\"app.job.download_export_results_not_enabled\",\"message\":\"Disabled\"}";
            using HttpClient http = ApiTestHttp.Create((_, _) => Task.FromResult(ApiTestHttp.Json(HttpStatusCode.NotImplemented, body)));
            using MattermostClient client = ApiTestHttp.Client(http);
            MattermostClientException? error = await Assert.ThrowsAsync<MattermostClientException>(() => client.DownloadJobResultsAsync("job-1"));
            Assert.That(error, Is.Not.Null);
            Assert.That(error.StatusCode, Is.EqualTo(HttpStatusCode.NotImplemented));
            Assert.That(error.ResponseJson, Is.EqualTo(body));
        }

        [Test]
        public async Task InvalidReportOptions_DoNotSendRequests()
        {
            using HttpClient http = ApiTestHttp.RejectRequests();
            using MattermostClient client = ApiTestHttp.Client(http);
            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => client.GetPostReportAsync("channel-1", perPage: 1001));
            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => client.GetPostReportAsync("channel-1", timeField: (PostReportTimeField)42));
            await Assert.ThrowsAsync<ArgumentException>(() => client.StartUserReportExportAsync(hideActive: true, hideInactive: true));
        }
    }
}
