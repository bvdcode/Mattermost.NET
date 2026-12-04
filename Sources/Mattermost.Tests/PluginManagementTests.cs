using Mattermost.Exceptions;
using Mattermost.Models.Plugins;
using System.Net;
using System.Text.Json;

namespace Mattermost.Tests
{
    public class PluginManagementTests
    {
        [TestCase(false)]
        [TestCase(true)]
        public async Task UploadsNativeMultipartAndReadsCreatedManifestAsync(bool force)
        {
            byte[] expected = [31, 139, 8, 0];
            using HttpClient http = ApiTestHttp.Create(async (request, token) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Post));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo("/chat/api/v4/plugins"));
                MultipartFormDataContent form = (MultipartFormDataContent)request.Content!;
                HttpContent[] parts = form.ToArray();
                Assert.That(parts, Has.Length.EqualTo(force ? 2 : 1));
                Assert.That(parts[0].Headers.ContentDisposition!.Name!.Trim('"'), Is.EqualTo("plugin"));
                Assert.That(parts[0].Headers.ContentDisposition!.FileName!.Trim('"'), Is.EqualTo("bundle.tar.gz"));
                Assert.That(await parts[0].ReadAsByteArrayAsync(token), Is.EqualTo(expected));
                if (force)
                {
                    Assert.That(parts[1].Headers.ContentDisposition!.Name!.Trim('"'), Is.EqualTo("force"));
                    Assert.That(await parts[1].ReadAsStringAsync(token), Is.EqualTo("true"));
                }
                return ApiTestHttp.Json(HttpStatusCode.Created, """{"id":"com.example.plugin","version":"1.2.3"}""");
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            using MemoryStream bundle = new MemoryStream(expected);
            PluginManifest manifest = await client.UploadPluginAsync("bundle.tar.gz", bundle, force);
            Assert.Multiple(() =>
            {
                Assert.That(manifest.Id, Is.EqualTo("com.example.plugin"));
                Assert.That(manifest.Version, Is.EqualTo("1.2.3"));
                Assert.That(bundle.CanRead, Is.False);
            });
        }

        [TestCase(false)]
        [TestCase(true)]
        public async Task EncodesUrlInstallationQueryWithoutRequestBodyAsync(bool force)
        {
            const string url = "https://packages.example/bundle.tar.gz?tag=v1%2B1&format=tgz";
            using HttpClient http = ApiTestHttp.Create((request, _) =>
            {
                string query = "?plugin_download_url=" + Uri.EscapeDataString(url) + (force ? "&force=true" : "");
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Post));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo("/chat/api/v4/plugins/install_from_url" + query));
                Assert.That(request.Content, Is.Null);
                return Task.FromResult(ApiTestHttp.Json(HttpStatusCode.Created, """{"id":"com.example.plugin"}"""));
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            PluginManifest manifest = await client.InstallPluginFromUrlAsync(url, force);
            Assert.That(manifest.Id, Is.EqualTo("com.example.plugin"));
        }

        [Test]
        public async Task DoesNotAddTheDownloadUrlToExceptionMetadataAsync()
        {
            using HttpClient http = ApiTestHttp.Create((_, _) =>
                Task.FromResult(ApiTestHttp.Json(HttpStatusCode.NotImplemented, """{"message":"Plugin upload is disabled"}""")));
            using MattermostClient client = ApiTestHttp.Client(http);
            MattermostClientException? error = await Assert.ThrowsAsync<MattermostClientException>(() =>
                client.InstallPluginFromUrlAsync("https://packages.example/archive.tar.gz?grant=temporary"));
            Assert.Multiple(() =>
            {
                Assert.That(error!.StatusCode, Is.EqualTo(HttpStatusCode.NotImplemented));
                Assert.That(error.RequestUri, Is.EqualTo("https://mattermost.example/chat/api/v4/plugins/install_from_url"));
            });
        }

        [TestCase("remove", "DELETE", "")]
        [TestCase("enable", "POST", "/enable")]
        [TestCase("disable", "POST", "/disable")]
        public async Task ChangesNativePluginLifecycleWithoutRequestBodyAsync(string operation, string method, string suffix)
        {
            using HttpClient http = ApiTestHttp.Create((request, _) =>
            {
                Assert.That(request.Method.Method, Is.EqualTo(method));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo("/chat/api/v4/plugins/plugin%2Fone" + suffix));
                Assert.That(request.Content, Is.Null);
                return Task.FromResult(ApiTestHttp.Json(HttpStatusCode.OK, """{"status":"OK"}"""));
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            await (operation switch
            {
                "remove" => client.RemovePluginAsync("plugin/one"),
                "enable" => client.EnablePluginAsync("plugin/one"),
                "disable" => client.DisablePluginAsync("plugin/one"),
                _ => throw new AssertionException("Unexpected plugin operation.")
            });
        }

        [Test]
        public async Task InstallsLatestMarketplaceVersionUsingOnlyTheIdentifierAsync()
        {
            using HttpClient http = ApiTestHttp.Create(async (request, token) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Post));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo("/chat/api/v4/plugins/marketplace"));
                using JsonDocument body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));
                Assert.That(body.RootElement.GetProperty("id").GetString(), Is.EqualTo("com.example.plugin"));
                Assert.That(body.RootElement.TryGetProperty("version", out _), Is.False);
                return ApiTestHttp.Json(HttpStatusCode.Created, """{"id":"com.example.plugin","version":"2.1.0"}""");
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            Assert.That((await client.InstallMarketplacePluginAsync(" com.example.plugin ")).Version, Is.EqualTo("2.1.0"));
        }

        [TestCase(true)]
        [TestCase(false)]
        public async Task SendsLocalPluginCommandWithoutAuthenticationAndAcceptsEmptySuccessAsync(bool reattach)
        {
            using HttpClient http = new HttpClient(new DelegateHttpMessageHandler(async (request, token) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Post));
                Assert.That(request.Headers.Authorization, Is.Null);
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo(reattach
                    ? "/chat/api/v4/plugins/reattach" : "/chat/api/v4/plugins/com.example.plugin/detach"));
                if (reattach)
                {
                    using JsonDocument body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));
                    JsonElement root = body.RootElement;
                    JsonElement connection = root.GetProperty("PluginReattachConfig");
                    JsonElement address = connection.GetProperty("Addr");
                    Assert.Multiple(() =>
                    {
                        Assert.That(root.GetProperty("Manifest").GetProperty("id").GetString(), Is.EqualTo("com.example.plugin"));
                        Assert.That(connection.GetProperty("Protocol").GetString(), Is.EqualTo("grpc"));
                        Assert.That(connection.GetProperty("ProtocolVersion").GetInt32(), Is.EqualTo(1));
                        Assert.That(connection.GetProperty("Pid").GetInt32(), Is.EqualTo(42));
                        Assert.That(address.GetProperty("Name").GetString(), Is.EqualTo("/tmp/test-plugin.sock"));
                        Assert.That(address.GetProperty("Net").GetString(), Is.EqualTo("unix"));
                    });
                }
                else
                {
                    Assert.That(request.Content, Is.Null);
                }
                return new HttpResponseMessage(HttpStatusCode.OK);
            }));
            using MattermostClient client = ApiTestHttp.Client(http);
            if (reattach)
            {
                await client.ReattachPluginAsync(new PluginManifest { Id = "com.example.plugin" }, "/tmp/test-plugin.sock", 42, 1);
            }
            else
            {
                await client.DetachPluginAsync("com.example.plugin");
            }
        }
    }
}
