using Mattermost.Exceptions;
using Mattermost.Models.Federation;
using System.Net;

namespace Mattermost.Tests
{
    [TestFixture]
    internal class SharedChannelApiTests
    {
        private const string Root = "/chat/api/v4/sharedchannels";
        private const string Remote = "/chat/api/v4/remotecluster/remote%2F1";
        private const string Channel = Remote + "/channels/channel%2F1";
        private const string Info = "{\"remote_id\":\"remote/1\",\"display_name\":\"Remote server\",\"last_ping_at\":4200000000000,\"site_url\":\"https://remote.example\"}";

        [TestCase("channels", Root + "/team%2F1?page=1&per_page=2", "[{\"id\":\"channel/1\",\"home\":true,\"readonly\":true}]")]
        [TestCase("info", Root + "/remote_info/remote%2F1?include_deleted=true", Info)]
        [TestCase("remotes", Root + "/channel%2F1/remotes", "[" + Info + "]")]
        [TestCase("relations", Remote + "/sharedchannelremotes?page=1&per_page=2&include_unconfirmed=true&exclude_home=true&include_deleted=true",
            "[{\"id\":\"relation-1\",\"last_post_id\":\"post-1\",\"last_post_create_id\":\"post-2\",\"last_members_sync_at\":4200000000000}]")]
        public async Task Reads_UseNativeRoutesAndModels(string operation, string route, string result)
        {
            using HttpClient http = ApiTestHttp.Create((request, _) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Get));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo(route));
                Assert.That(request.Content, Is.Null);
                return Task.FromResult(ApiTestHttp.Json(HttpStatusCode.OK, result));
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            switch (operation)
            {
                case "channels":
                    SharedChannel channel = (await client.GetSharedChannelsAsync("team/1", 1, 2)).Single();
                    Assert.That(channel.Id, Is.EqualTo("channel/1"));
                    Assert.That(channel.IsReadOnly && channel.IsHome, Is.True);
                    break;
                case "info": Assert.That((await client.GetRemoteClusterInfoAsync("remote/1", true)).SiteUrl, Is.EqualTo("https://remote.example")); break;
                case "remotes": Assert.That((await client.GetSharedChannelRemotesAsync("channel/1")).Single().LastPingAt, Is.EqualTo(4200000000000)); break;
                case "relations":
                    SharedChannelRemote relation = (await client.GetSharedChannelRemotesByRemoteClusterAsync("remote/1", 1, 2,
                        includeUnconfirmed: true, excludeHome: true, includeDeleted: true)).Single();
                    Assert.That(relation.LastPostId, Is.EqualTo("post-1"));
                    Assert.That(relation.LastPostCreateId, Is.EqualTo("post-2"));
                    Assert.That(relation.LastMembersSyncAt, Is.EqualTo(4200000000000));
                    break;
                default: throw new ArgumentOutOfRangeException(nameof(operation));
            }
        }

        [Test]
        public async Task Invite_UsesPostWithoutBody()
        {
            using HttpClient http = ApiTestHttp.Create((request, _) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Post));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo(Channel + "/invite"));
                Assert.That(request.Content, Is.Null);
                return Task.FromResult(ApiTestHttp.Json(HttpStatusCode.OK, "{\"status\":\"OK\"}"));
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            await client.InviteRemoteClusterToChannelAsync(" remote/1 ", " channel/1 ");
        }

        [TestCase(HttpStatusCode.OK, true)]
        [TestCase(HttpStatusCode.NoContent, false)]
        public async Task Uninvite_AcceptsTheNativeNoContentResponse(HttpStatusCode status, bool removed)
        {
            using HttpClient http = ApiTestHttp.Create((request, _) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Post));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo(Channel + "/uninvite"));
                Assert.That(request.Content, Is.Null);
                return Task.FromResult(status == HttpStatusCode.NoContent ? new HttpResponseMessage(status)
                    : ApiTestHttp.Json(status, "{\"status\":\"OK\"}"));
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            Assert.That(await client.UninviteRemoteClusterFromChannelAsync("remote/1", "channel/1"), Is.EqualTo(removed));
        }

        [Test]
        public async Task Uninvite_PropagatesServerErrorRatherThanReturningFalse()
        {
            using HttpClient http = ApiTestHttp.Create((_, _) => Task.FromResult(ApiTestHttp.Json(HttpStatusCode.NotImplemented,
                "{\"message\":\"Remote cluster service unavailable.\"}")));
            using MattermostClient client = ApiTestHttp.Client(http);
            MattermostClientException? error = await Assert.ThrowsAsync<MattermostClientException>(() =>
                client.UninviteRemoteClusterFromChannelAsync("remote/1", "channel/1"));
            Assert.That(error!.StatusCode, Is.EqualTo(HttpStatusCode.NotImplemented));
            Assert.That(error.Message, Is.EqualTo("Remote cluster service unavailable."));
        }
    }
}
