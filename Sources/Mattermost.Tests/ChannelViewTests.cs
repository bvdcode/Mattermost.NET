using Mattermost.Models.Channels;
using Mattermost.Models.Posts;
using Mattermost.Models.Responses;
using System.Net;
using System.Text.Json;

namespace Mattermost.Tests
{
    [TestFixture]
    internal class ChannelViewTests
    {
        private const string Views = "/chat/api/v4/channels/channel%2F1/views";
        private const string ViewPath = Views + "/view%2F1";
        private const string View = "{\"id\":\"view/1\",\"channel_id\":\"channel/1\",\"creator_id\":\"user-1\",\"title\":\"Board\","
            + "\"type\":\"kanban\",\"sort_order\":2,\"create_at\":4200000000000,\"props\":{\"group_by\":{\"field_id\":\"field-1\",\"columns\":[]}}}";

        [TestCase(false, "")]
        [TestCase(true, "&include_total_count=true")]
        public async Task List_HandlesBothNativeResponseShapes(bool count, string suffix)
        {
            using HttpClient http = ApiTestHttp.Create((request, _) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Get));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo(Views + "?page=2&per_page=3" + suffix));
                string list = "[" + View + "]";
                return Task.FromResult(ApiTestHttp.Json(HttpStatusCode.OK, count ? "{\"views\":" + list + ",\"total_count\":8}" : list));
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            ChannelViewPage page = await client.GetChannelViewsAsync(" channel/1 ", 2, 3, count);
            ChannelView response = page.Views.Single();
            Assert.That(response.Id, Is.EqualTo("view/1"));
            Assert.That(response.CreatedAt, Is.EqualTo(4200000000000));
            Assert.That(response.Props!["group_by"].GetProperty("field_id").GetString(), Is.EqualTo("field-1"));
            Assert.That(page.TotalCount, Is.EqualTo(count ? 8L : (long?)null));
        }

        [Test]
        public async Task Create_SendsViewSettingsWithoutServerFields()
        {
            using HttpClient http = ApiTestHttp.Create(async (request, token) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Post));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo(Views));
                using JsonDocument body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));
                Assert.That(body.RootElement.EnumerateObject().Select(property => property.Name),
                    Is.EquivalentTo(new[] { "title", "type", "description", "sort_order", "props" }));
                Assert.That(body.RootElement.GetProperty("props").GetProperty("group_by").GetProperty("field_id").GetString(), Is.EqualTo("field-1"));
                return ApiTestHttp.Json(HttpStatusCode.Created, View);
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            ChannelView response = await client.CreateChannelViewAsync("channel/1", JsonSerializer.Deserialize<ChannelView>(View)!);
            Assert.That(response.Type, Is.EqualTo("kanban"));
            Assert.That(response.CreatorId, Is.EqualTo("user-1"));
        }

        [TestCase("GET")]
        [TestCase("PATCH")]
        [TestCase("DELETE")]
        public async Task Item_UsesChannelAndViewAndPreservesEmptyPatchFields(string method)
        {
            using HttpClient http = ApiTestHttp.Create(async (request, token) =>
            {
                Assert.That(request.Method.Method, Is.EqualTo(method));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo(ViewPath));
                if (method == "PATCH")
                {
                    using JsonDocument body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));
                    Assert.That(body.RootElement.GetProperty("description").GetString(), Is.Empty);
                    Assert.That(body.RootElement.GetProperty("sort_order").GetInt64(), Is.Zero);
                    Assert.That(body.RootElement.EnumerateObject().Count(), Is.EqualTo(2));
                }
                else { Assert.That(request.Content, Is.Null); }
                return ApiTestHttp.Json(HttpStatusCode.OK, method == "DELETE" ? "{\"status\":\"OK\"}" : View);
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            switch (method)
            {
                case "GET": Assert.That((await client.GetChannelViewAsync("channel/1", "view/1")).Id, Is.EqualTo("view/1")); break;
                case "PATCH": Assert.That((await client.PatchChannelViewAsync("channel/1", "view/1",
                    new ChannelViewPatch { Description = "", SortOrder = 0 })).Title, Is.EqualTo("Board")); break;
                case "DELETE": await client.DeleteChannelViewAsync("channel/1", "view/1"); break;
                default: throw new ArgumentOutOfRangeException(nameof(method));
            }
        }

        [Test]
        public async Task Reorder_SendsNativeIntegerBody()
        {
            using HttpClient http = ApiTestHttp.Create(async (request, token) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Post));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo(ViewPath + "/sort_order"));
                Assert.That(await request.Content!.ReadAsStringAsync(token), Is.EqualTo("2"));
                return ApiTestHttp.Json(HttpStatusCode.OK, "[" + View + "]");
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            Assert.That((await client.ReorderChannelViewAsync("channel/1", "view/1", 2)).Single().SortOrder, Is.EqualTo(2));
        }

        [Test]
        public async Task Posts_PreserveHydratedPropertiesAndFullReplyTimestamp()
        {
            const string response = "{\"order\":[\"post-1\"],\"posts\":{\"post-1\":{\"id\":\"post-1\",\"message\":\"Card\",\"last_reply_at\":4200000000000,"
                + "\"metadata\":{\"property_values\":[{\"field_id\":\"field-1\",\"value\":[\"option-1\"]}],\"property_values_unavailable\":true,\"reactions\":[]}}},\"has_next\":true}";
            using HttpClient http = ApiTestHttp.Create((request, _) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Get));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo(ViewPath + "/posts?page=1&per_page=2&propertyGroup=boards%2Blocal"));
                return Task.FromResult(ApiTestHttp.Json(HttpStatusCode.OK, response));
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            ChannelViewPostsResponse posts = await client.GetPostsForChannelViewAsync("channel/1", "view/1", 1, 2, "boards+local");
            ChannelViewPost post = posts.Posts[posts.Order.Single()];
            Assert.That(posts.HasNext, Is.True);
            Assert.That(post.Text, Is.EqualTo("Card"));
            PostSnapshot snapshot = post;
            Assert.That(snapshot.LastReplyAt, Is.EqualTo(4200000000000L));
            Assert.That(post, Is.Not.InstanceOf<Post>());
            Assert.That(post.Metadata!.PropertyValues!.Single().Value[0].GetString(), Is.EqualTo("option-1"));
            Assert.That(post.Metadata.PropertyValuesUnavailable, Is.True);
            Assert.That(post.Metadata.AdditionalData!["reactions"].GetArrayLength(), Is.Zero);
        }
    }
}
