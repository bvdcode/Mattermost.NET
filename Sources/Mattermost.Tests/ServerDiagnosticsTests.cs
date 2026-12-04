using Mattermost.Models;
using System.Net;

namespace Mattermost.Tests
{
    public class ServerDiagnosticsTests
    {
        [Test]
        public async Task ReadsClusterNodeStatusAsync()
        {
            using HttpClient http = ApiTestHttp.Create((request, _) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Get));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo("/chat/api/v4/cluster/status"));
                return Task.FromResult(ApiTestHttp.Json(HttpStatusCode.OK, """
                    [{"id":"node","version":"12.1.1","schema_version":"135","config_hash":"hash","ipaddress":"192.0.2.1","hostname":"node.example"}]
                    """));
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            ClusterNodeStatus status = (await client.GetClusterStatusAsync()).Single();
            Assert.Multiple(() =>
            {
                Assert.That(status.Id, Is.EqualTo("node"));
                Assert.That(status.IpAddress, Is.EqualTo("192.0.2.1"));
                Assert.That(status.SchemaVersion, Is.EqualTo("135"));
                Assert.That(status.ConfigHash, Is.EqualTo("hash"));
            });
        }

        [Test]
        public async Task DownloadsSupportPacketWithOneParameterPerPluginAsync()
        {
            byte[] archive = [80, 75, 3, 4, 0, 1];
            using HttpClient http = ApiTestHttp.Create((request, _) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Get));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo(
                    "/chat/api/v4/system/support_packet?basic_server_logs=false&plugin_packets=plugin.one&plugin_packets=plugin%2Ftwo"));
                Assert.That(request.Content, Is.Null);
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(archive) });
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            Assert.That(await client.DownloadSupportPacketAsync(false, [" plugin.one ", "plugin/two"]), Is.EqualTo(archive));
        }

        [Test]
        public async Task RunsIntegrityCheckThroughLocalModeWithoutSessionAsync()
        {
            using HttpClient http = new HttpClient(new DelegateHttpMessageHandler((request, _) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Post));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo("/chat/api/v4/integrity"));
                Assert.That(request.Headers.Authorization, Is.Null);
                Assert.That(request.Content, Is.Null);
                return Task.FromResult(ApiTestHttp.Json(HttpStatusCode.OK,
                    """[{"data":{"parent_name":"Channels","records":[]},"err":null},{"data":null,"err":{"message":"Check failed"}}]"""));
            }));
            using MattermostClient client = ApiTestHttp.Client(http);
            IReadOnlyList<DatabaseIntegrityResult> result = await client.CheckDatabaseIntegrityAsync();
            Assert.Multiple(() =>
            {
                Assert.That(result[0].Data!.Value.GetProperty("parent_name").GetString(), Is.EqualTo("Channels"));
                Assert.That(result[0].Error, Is.Null);
                Assert.That(result[1].Error!.Value.GetProperty("message").GetString(), Is.EqualTo("Check failed"));
            });
        }
    }
}
