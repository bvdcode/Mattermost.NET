using Mattermost.Models.Responses;
using System.Net;
using System.Text.Json;

namespace Mattermost.Tests
{
    internal class SearchAndExportTests
    {
        [TestCase(false)]
        [TestCase(true)]
        public async Task TestsElasticsearchUsingOptionalNativeConfigurationAsync(bool supplyConfiguration)
        {
            const string endpoint = "http://search.example.invalid:9200";
            using HttpClient http = ApiTestHttp.Create(async (request, token) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Post));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo("/chat/api/v4/elasticsearch/test"));
                if (supplyConfiguration)
                {
                    using JsonDocument body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));
                    Assert.That(body.RootElement.GetProperty("ElasticsearchSettings").GetProperty("ConnectionURL").GetString(),
                        Is.EqualTo(endpoint));
                }
                else
                {
                    Assert.That(request.Content, Is.Null);
                }
                return ApiTestHttp.Json(HttpStatusCode.OK, """{"status":"OK"}""");
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            Dictionary<string, JsonElement>? configuration = supplyConfiguration
                ? new Dictionary<string, JsonElement>
                {
                    ["ElasticsearchSettings"] = JsonSerializer.SerializeToElement(new { ConnectionURL = endpoint })
                }
                : null;
            await client.TestElasticsearchAsync(configuration);
        }

        [TestCase(false, "")]
        [TestCase(true, "?index=posts%2Farchive&index=users%20local")]
        public async Task PurgeSendsEachIndexInASeparateParameterAsync(bool specifyIndexes, string query)
        {
            using HttpClient http = ApiTestHttp.Create((request, _) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Post));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo("/chat/api/v4/elasticsearch/purge_indexes" + query));
                Assert.That(request.Content, Is.Null);
                return Task.FromResult(ApiTestHttp.Json(HttpStatusCode.OK, """{"status":"OK"}"""));
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            await client.PurgeElasticsearchIndexesAsync(specifyIndexes ? [" posts/archive ", " users local "] : null);
        }

        [Test]
        public void EmptyIndexSelectionDoesNotPurgeEverything()
        {
            using HttpClient http = ApiTestHttp.RejectRequests();
            using MattermostClient client = ApiTestHttp.Client(http);
            Assert.Throws<ArgumentException>(() => client.PurgeElasticsearchIndexesAsync([]));
        }

        [Test]
        public async Task RequestsSignedExportUrlWithoutFollowingItAsync()
        {
            const string signed = "https://exports.example.invalid/dump.zip?signature=fixture";
            using HttpClient http = ApiTestHttp.Create((request, _) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Post));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo("/chat/api/v4/exports/A%20test%232.zip/presign-url"));
                Assert.That(request.Content, Is.Null);
                return Task.FromResult(ApiTestHttp.Json(HttpStatusCode.OK,
                    """{"url":"https://exports.example.invalid/dump.zip?signature=fixture","expiration":1800000000000}"""));
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            PresignedExportUrl result = await client.CreatePresignedExportUrlAsync("A test#2.zip");
            Assert.That(result.Url, Is.EqualTo(signed));
            Assert.That(result.ExpirationNanoseconds, Is.EqualTo(1800000000000L));
        }
    }
}
