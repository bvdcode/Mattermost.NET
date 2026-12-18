using System.Net;

namespace Mattermost.Tests
{
    [TestFixture]
    internal class RequestIdentifierTests
    {
        [Test]
        public async Task UserLookups_KeepTheEntireIdentifierInOnePathSegment()
        {
            var paths = new List<string>();
            using HttpClient http = CapturePaths(paths);
            using MattermostClient client = ApiTestHttp.Client(http);

            await client.GetUserByEmailAsync(" first#tag+work@example.org ");
            await client.GetUserByUsernameAsync("@name?#");
            await client.GetUserAsync("user/1");

            Assert.That(paths, Is.EqualTo(new[]
            {
                "/chat/api/v4/users/email/first%23tag%2Bwork%40example.org",
                "/chat/api/v4/users/username/name%3F%23",
                "/chat/api/v4/users/user%2F1"
            }));
        }

        [Test]
        public async Task ChannelOperations_EscapeChannelAndMemberIds()
        {
            var paths = new List<string>();
            using HttpClient http = CapturePaths(paths);
            using MattermostClient client = ApiTestHttp.Client(http);

            await client.GetChannelAsync("channel/1");
            await client.AddUserToChannelAsync("channel/1", "user-1");
            await client.DeleteUserFromChannelAsync("channel/1", "user?#");
            await client.ArchiveChannelAsync("channel/1");
            await client.SetChannelCallStateAsync("channel/1", true);

            const string channel = "/chat/api/v4/channels/channel%2F1";
            Assert.That(paths, Is.EqualTo(new[]
            {
                channel, channel + "/members", channel + "/members/user%3F%23", channel,
                "/chat/plugins/com.mattermost.calls/channel%2F1"
            }));
        }

        [Test]
        public async Task PostOperations_EncodePostIdsAndPagingValuesOnce()
        {
            var paths = new List<string>();
            using HttpClient http = CapturePaths(paths);
            using MattermostClient client = ApiTestHttp.Client(http);

            const string id = "post/1?#";
            await client.GetPostAsync(id);
            await client.UpdatePostAsync(id, "text");
            await client.UpdatePostWithRawPropsAsync(id, "text");
            await client.DeletePostAsync(id);
            await client.GetThreadPostsAsync(id, "a&b", 1795000000000L);
            await client.GetChannelPostsAsync("channel/1", beforePostId: "a&b", afterPostId: "c+d");

            const string post = "/chat/api/v4/posts/post%2F1%3F%23";
            Assert.That(paths, Is.EqualTo(new[]
            {
                post, post + "/patch", post + "/patch", post, post + "/thread?fromCreateAt=1795000000000&fromPost=a%26b",
                "/chat/api/v4/channels/channel%2F1/posts?page=0&per_page=60&include_deleted=False&before=a%26b&after=c%2Bd"
            }));
        }

        [Test]
        public async Task FileReads_EscapeFileIds()
        {
            var paths = new List<string>();
            using HttpClient http = CapturePaths(paths);
            using MattermostClient client = ApiTestHttp.Client(http);

            await client.GetFileAsync("file/1");
            using Stream stream = await client.GetFileStreamAsync("file/1");
            await client.GetFileDetailsAsync("file/1");

            const string file = "/chat/api/v4/files/file%2F1";
            Assert.That(paths, Is.EqualTo(new[] { file, file, file + "/info" }));
        }

        [TestCase(".")]
        [TestCase(" .. ")]
        public void DeletePost_RejectsRelativePathSegments(string id)
        {
            using HttpClient http = ApiTestHttp.RejectRequests();
            using MattermostClient client = ApiTestHttp.Client(http);

            Assert.Throws<ArgumentException>(() => client.DeletePostAsync(id));
        }

        private static HttpClient CapturePaths(List<string> paths) => ApiTestHttp.Create((request, _) =>
        {
            paths.Add(request.RequestUri!.PathAndQuery);
            return Task.FromResult(ApiTestHttp.Json(HttpStatusCode.OK, "{}"));
        });
    }
}
