using Mattermost.Exceptions;
using Mattermost.Models;
using System.Net;
using System.Text.Json;

namespace Mattermost.Tests
{
    public class IpFilteringTests
    {
        [Test]
        public async Task ReadsFilterListAndCallerAddressAsync()
        {
            using HttpClient http = ApiTestHttp.Create((request, _) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Get));
                Assert.That(request.Content, Is.Null);
                string json = request.RequestUri!.PathAndQuery switch
                {
                    "/chat/api/v4/ip_filtering" =>
                        """[{"cidr_block":"2001:db8::/32","description":"Office","enabled":false,"owner_id":"owner"}]""",
                    "/chat/api/v4/ip_filtering/my_ip" => """{"ip":"2001:db8::1"}""",
                    _ => throw new AssertionException("Unexpected IP filter route.")
                };
                return Task.FromResult(ApiTestHttp.Json(HttpStatusCode.OK, json));
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            AllowedIpRange range = (await client.GetIpFiltersAsync()).Single();
            Assert.Multiple(() =>
            {
                Assert.That(range.CidrBlock, Is.EqualTo("2001:db8::/32"));
                Assert.That(range.OwnerId, Is.EqualTo("owner"));
                Assert.That(range.Description, Is.EqualTo("Office"));
                Assert.That(range.Enabled, Is.False);
            });
            Assert.That(await client.GetMyIpAddressAsync(), Is.EqualTo("2001:db8::1"));
        }

        [TestCase(false)]
        [TestCase(true)]
        public async Task UsesWholeNativeArrayWhenApplyingFiltersAsync(bool empty)
        {
            using HttpClient http = ApiTestHttp.Create(async (request, token) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Post));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo("/chat/api/v4/ip_filtering"));
                string json = await request.Content!.ReadAsStringAsync(token);
                using JsonDocument body = JsonDocument.Parse(json);
                Assert.That(body.RootElement.GetArrayLength(), Is.EqualTo(empty ? 0 : 1));
                if (!empty)
                {
                    JsonElement range = body.RootElement[0];
                    Assert.Multiple(() =>
                    {
                        Assert.That(range.GetProperty("cidr_block").GetString(), Is.EqualTo("192.0.2.0/24"));
                        Assert.That(range.GetProperty("description").GetString(), Is.EqualTo("Office"));
                        Assert.That(range.GetProperty("enabled").GetBoolean(), Is.False);
                        Assert.That(range.GetProperty("owner_id").GetString(), Is.EqualTo("owner"));
                    });
                }
                return ApiTestHttp.Json(HttpStatusCode.OK, json);
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            AllowedIpRange[] ranges = empty ? [] : [new AllowedIpRange
            {
                CidrBlock = "192.0.2.0/24",
                Description = "Office",
                OwnerId = "owner",
                Enabled = false
            }];
            Assert.That(await client.ApplyIpFiltersAsync(ranges), Has.Count.EqualTo(ranges.Length));
        }

        [Test]
        public async Task PreservesCloudAvailabilityErrorAsync()
        {
            const string body = """{"id":"api.context.ip_filtering.not_available.app_error","message":"IP filtering is not available"}""";
            using HttpClient http = ApiTestHttp.Create((_, _) => Task.FromResult(ApiTestHttp.Json(HttpStatusCode.NotImplemented, body)));
            using MattermostClient client = ApiTestHttp.Client(http);
            MattermostClientException? error = await Assert.ThrowsAsync<MattermostClientException>(() => client.GetIpFiltersAsync());
            Assert.That(error!.StatusCode, Is.EqualTo(HttpStatusCode.NotImplemented));
            Assert.That(error.ResponseJson, Is.EqualTo(body));
        }
    }
}
