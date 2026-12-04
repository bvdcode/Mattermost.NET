using Mattermost.Models;
using System.Net;
using System.Text.Json;

namespace Mattermost.Tests
{
    public class DeliveryTrackingTests
    {
        [Test]
        public async Task ReadsNativePascalCaseSettingsAsync()
        {
            using HttpClient http = ApiTestHttp.Create((request, _) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Get));
                Assert.That(request.RequestUri!.AbsolutePath, Is.EqualTo("/chat/api/v4/delivery_tracking/config"));
                Assert.That(request.Content, Is.Null);
                return Task.FromResult(ApiTestHttp.Json(HttpStatusCode.OK,
                    """{"Enable":true,"EnableForAllChannels":false,"ChannelIds":["channel-1"]}"""));
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            DeliveryTrackingConfig config = await client.GetDeliveryTrackingConfigAsync();
            Assert.Multiple(() =>
            {
                Assert.That(config.Enable, Is.True);
                Assert.That(config.EnableForAllChannels, Is.False);
                Assert.That(config.ChannelIds, Is.EqualTo(new[] { "channel-1" }));
            });
        }

        [TestCase(null, true)]
        [TestCase("", true)]
        [TestCase("channel-1", false)]
        public async Task DistinguishesPreservedClearedAndReplacedChannelListsAsync(string? channelId, bool all)
        {
            string[]? channels = channelId is null ? null : channelId.Length == 0 ? [] : [channelId];
            using HttpClient http = ApiTestHttp.Create(async (request, token) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Put));
                Assert.That(request.RequestUri!.AbsolutePath, Is.EqualTo("/chat/api/v4/delivery_tracking/config"));
                using JsonDocument document = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));
                JsonElement body = document.RootElement;
                Assert.Multiple(() =>
                {
                    Assert.That(body.GetProperty("Enable").GetBoolean(), Is.False);
                    Assert.That(body.GetProperty("EnableForAllChannels").GetBoolean(), Is.EqualTo(all));
                    Assert.That(body.TryGetProperty("ChannelIds", out JsonElement ids), Is.EqualTo(channels is not null));
                    if (channels is not null)
                    {
                        Assert.That(ids.Deserialize<string[]>(), Is.EqualTo(channels));
                    }
                });
                return ApiTestHttp.Json(HttpStatusCode.OK, """{"status":"OK"}""");
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            await client.UpdateDeliveryTrackingConfigAsync(false, all, channels);
        }

        [Test]
        public async Task RequiresExplicitChannelListWhenTrackingSelectedChannelsAsync()
        {
            using HttpClient http = ApiTestHttp.RejectRequests();
            using MattermostClient client = ApiTestHttp.Client(http);
            ArgumentException? exception = await Assert.ThrowsAsync<ArgumentException>(() =>
                client.UpdateDeliveryTrackingConfigAsync(true, false, []));
            Assert.That(exception!.ParamName, Is.EqualTo("channelIds"));
        }
    }
}
