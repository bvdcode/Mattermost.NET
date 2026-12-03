using Mattermost.Exceptions;
using Mattermost.Models;
using System.Net;
using System.Text.Json;

namespace Mattermost.Tests
{
    public class PushAcknowledgementTests
    {
        [TestCase("", null)]
        [TestCase("null", null)]
        [TestCase("""{"status":"OK"}""", "status")]
        [TestCase("""{"post_id":"post-1","message":"Post preview"}""", "message")]
        public async Task ReadsNativePushAcknowledgementResponseAsync(string responseBody, string? responseProperty)
        {
            using HttpClient http = ApiTestHttp.Create(async (request, token) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Post));
                Assert.That(request.RequestUri!.AbsolutePath, Is.EqualTo("/chat/api/v4/notifications/ack"));
                using JsonDocument document = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));
                JsonElement body = document.RootElement;
                Assert.Multiple(() =>
                {
                    Assert.That(body.GetProperty("id").GetString(), Is.EqualTo("ack-1"));
                    Assert.That(body.GetProperty("received_at").GetInt64(), Is.EqualTo(1795000000000L));
                    Assert.That(body.GetProperty("platform").GetString(), Is.EqualTo("ios"));
                    Assert.That(body.GetProperty("type").GetString(), Is.EqualTo("message"));
                    Assert.That(body.GetProperty("post_id").GetString(), Is.EqualTo("post-1"));
                    Assert.That(body.GetProperty("is_id_loaded").GetBoolean(), Is.True);
                });
                return ApiTestHttp.Json(HttpStatusCode.OK, responseBody);
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            JsonElement? result = await client.AcknowledgePushNotificationAsync(new PushNotificationAcknowledgement
            {
                Id = "ack-1",
                ReceivedAt = 1795000000000L,
                Platform = "ios",
                Type = "message",
                PostId = "post-1",
                IsIdLoaded = true
            });
            if (responseProperty is null)
            {
                Assert.That(result, Is.Null);
            }
            else
            {
                using JsonDocument expected = JsonDocument.Parse(responseBody);
                Assert.That(result!.Value.GetProperty(responseProperty).GetString(), Is.EqualTo(expected.RootElement.GetProperty(responseProperty).GetString()));
            }
        }

        [Test]
        public async Task PreservesServerErrorForDisabledPushAcknowledgementsAsync()
        {
            const string responseBody = """{"id":"api.push_notification.disabled.app_error","message":"Push notifications are disabled"}""";
            using HttpClient http = ApiTestHttp.Create((_, _) =>
                Task.FromResult(ApiTestHttp.Json(HttpStatusCode.NotImplemented, responseBody)));
            using MattermostClient client = ApiTestHttp.Client(http);
            MattermostClientException? exception = await Assert.ThrowsAsync<MattermostClientException>(() =>
                client.AcknowledgePushNotificationAsync(new PushNotificationAcknowledgement { Id = "ack-1" }));
            Assert.Multiple(() =>
            {
                Assert.That(exception!.StatusCode, Is.EqualTo(HttpStatusCode.NotImplemented));
                Assert.That(exception.ResponseJson, Is.EqualTo(responseBody));
            });
        }
    }
}
