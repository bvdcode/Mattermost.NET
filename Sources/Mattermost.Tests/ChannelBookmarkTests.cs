using Mattermost.Exceptions;
using Mattermost.Models.Channels;
using Mattermost.Models.Responses;
using System.Net;
using System.Text.Json;

namespace Mattermost.Tests
{
    [TestFixture]
    internal class ChannelBookmarkTests
    {
        private const string CollectionPath = "/chat/api/v4/channels/channel%2F1/bookmarks";
        private const string ItemPath = CollectionPath + "/bookmark%2F1";
        private const string NativeBookmark = "{\"id\":\"bookmark/1\",\"channel_id\":\"channel/1\",\"owner_id\":\"user-1\","
            + "\"display_name\":\"Quarterly report\",\"type\":\"file\",\"file_id\":\"file-1\",\"sort_order\":3,\"create_at\":4123456789012,"
            + "\"original_id\":\"original-1\",\"parent_id\":\"parent-1\",\"file\":{\"id\":\"file-1\",\"name\":\"report.pdf\",\"size\":5500000000}}";
        private const string NativeDeleted = "{\"id\":\"old-bookmark\",\"delete_at\":4123456789999}";

        [TestCase(null, "")]
        [TestCase(4123456789012, "?bookmarks_since=4123456789012")]
        public async Task List_UsesNativePathAndPreservesFileInfo(long? since, string query)
        {
            using HttpClient http = ApiTestHttp.Create((request, _) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Get));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo(CollectionPath + query));
                Assert.That(request.Content, Is.Null);
                return Task.FromResult(ApiTestHttp.Json(HttpStatusCode.OK, "[" + NativeBookmark + "]"));
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            ChannelBookmark result = (await client.GetChannelBookmarksAsync(" channel/1 ", since)).Single();
            Assert.That(result.CreatedAt, Is.EqualTo(4123456789012));
            Assert.That(result.File!.Size, Is.EqualTo(5500000000));
            Assert.That(result.OriginalId, Is.EqualTo("original-1"));
            Assert.That(result.ParentId, Is.EqualTo("parent-1"));
        }

        [Test]
        public async Task Create_UsesOnlyWritableFields()
        {
            ChannelBookmark input = JsonSerializer.Deserialize<ChannelBookmark>(NativeBookmark)!;
            using HttpClient http = ApiTestHttp.Create(async (request, token) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Post));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo(CollectionPath));
                using JsonDocument document = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));
                JsonElement body = document.RootElement;
                Assert.That(body.GetProperty("type").GetString(), Is.EqualTo("file"));
                Assert.That(body.GetProperty("file_id").GetString(), Is.EqualTo("file-1"));
                Assert.That(body.GetProperty("display_name").GetString(), Is.EqualTo("Quarterly report"));
                Assert.That(body.EnumerateObject().Select(property => property.Name), Is.EquivalentTo(
                    new[] { "type", "file_id", "display_name", "link_url", "image_url", "emoji" }));
                return ApiTestHttp.Json(HttpStatusCode.Created, NativeBookmark);
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            Assert.That((await client.CreateChannelBookmarkAsync("channel/1", input)).Id, Is.EqualTo("bookmark/1"));
        }

        [Test]
        public async Task Update_OmitsNullFieldsAndReturnsBothBookmarkRecords()
        {
            using HttpClient http = ApiTestHttp.Create(async (request, token) =>
            {
                Assert.That(request.Method.Method, Is.EqualTo("PATCH"));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo(ItemPath));
                using JsonDocument document = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));
                Assert.That(document.RootElement.GetProperty("emoji").GetString(), Is.Empty);
                Assert.That(document.RootElement.GetProperty("image_url").GetString(), Is.Empty);
                Assert.That(document.RootElement.GetProperty("sort_order").GetInt64(), Is.Zero);
                Assert.That(document.RootElement.EnumerateObject().Count(), Is.EqualTo(3));
                return ApiTestHttp.Json(HttpStatusCode.OK, "{\"updated\":" + NativeBookmark + ",\"deleted\":" + NativeDeleted + "}");
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            UpdateChannelBookmarkResponse result = await client.UpdateChannelBookmarkAsync("channel/1", "bookmark/1",
                new ChannelBookmarkPatch { Emoji = "", ImageUrl = "", SortOrder = 0 });
            Assert.That(result.Updated!.Id, Is.EqualTo("bookmark/1"));
            Assert.That(result.Deleted!.DeletedAt, Is.EqualTo(4123456789999));
        }

        [Test]
        public async Task Reorder_SendsAnIntegerPayloadAndReturnsAffectedBookmarks()
        {
            using HttpClient http = ApiTestHttp.Create(async (request, token) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Post));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo(ItemPath + "/sort_order"));
                Assert.That(await request.Content!.ReadAsStringAsync(token), Is.EqualTo("3"));
                return ApiTestHttp.Json(HttpStatusCode.OK, "[" + NativeBookmark + "]");
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            Assert.That((await client.ReorderChannelBookmarkAsync("channel/1", "bookmark/1", 3)).Single().SortOrder, Is.EqualTo(3));
        }

        [Test]
        public async Task Delete_ReturnsTheArchivedBookmark()
        {
            using HttpClient http = ApiTestHttp.Create((request, _) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Delete));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo(ItemPath));
                Assert.That(request.Content, Is.Null);
                return Task.FromResult(ApiTestHttp.Json(HttpStatusCode.OK, NativeDeleted));
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            Assert.That((await client.DeleteChannelBookmarkAsync("channel/1", "bookmark/1")).DeletedAt, Is.EqualTo(4123456789999));
        }

        [Test]
        public async Task List_PropagatesLicenseRequirement()
        {
            using HttpClient http = ApiTestHttp.Create((_, _) => Task.FromResult(ApiTestHttp.Json(HttpStatusCode.NotImplemented,
                "{\"id\":\"api.channel.bookmark.channel_bookmark.license.error\",\"message\":\"License required\"}")));
            using MattermostClient client = ApiTestHttp.Client(http);
            MattermostClientException? error = await Assert.ThrowsAsync<MattermostClientException>(() => client.GetChannelBookmarksAsync("channel/1"));
            Assert.That(error!.StatusCode, Is.EqualTo(HttpStatusCode.NotImplemented));
            Assert.That(error.Message, Is.EqualTo("License required"));
        }
    }
}
