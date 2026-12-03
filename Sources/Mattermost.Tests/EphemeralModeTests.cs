using System.Net;
using System.Text.Json;

namespace Mattermost.Tests
{
    public class EphemeralModeTests
    {
        [TestCase(false)]
        [TestCase(true)]
        public async Task ReportsSuccessfulAndFailedCleanupAsync(bool failed)
        {
            using HttpClient http = ApiTestHttp.Create(async (request, token) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Post));
                Assert.That(request.RequestUri!.AbsolutePath, Is.EqualTo("/chat/api/v4/ephemeral_mode/cleanup"));
                using JsonDocument document = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));
                JsonElement body = document.RootElement;
                Assert.Multiple(() =>
                {
                    Assert.That(body.GetProperty("cleanup_at").GetInt64(), Is.EqualTo(1795000000000L));
                    Assert.That(body.GetProperty("posts_deleted").Deserialize<long?>(), Is.EqualTo(failed ? (long?)null : 0L));
                    Assert.That(body.GetProperty("playbook_runs_deleted").Deserialize<long?>(), Is.EqualTo(failed ? (long?)null : 3L));
                    Assert.That(body.GetProperty("error_reason").GetString(), Is.EqualTo(failed ? string.Empty : null));
                });
                return ApiTestHttp.Json(HttpStatusCode.OK, """{"status":"OK"}""");
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            await client.ReportEphemeralCleanupAsync(failed ? null : 0L, failed ? null : 3L, 1795000000000L,
                errorReason: failed ? string.Empty : null);
        }

        [TestCase(false)]
        [TestCase(true)]
        public async Task ReportsOfflinePurgeWithMinutesOrFailureReasonAsync(bool failed)
        {
            using HttpClient http = ApiTestHttp.Create(async (request, token) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Post));
                Assert.That(request.RequestUri!.AbsolutePath, Is.EqualTo("/chat/api/v4/ephemeral_mode/purge"));
                using JsonDocument document = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));
                JsonElement body = document.RootElement;
                Assert.Multiple(() =>
                {
                    Assert.That(body.GetProperty("offline_time_minutes").Deserialize<long?>(), Is.EqualTo(failed ? (long?)null : 1440L));
                    Assert.That(body.GetProperty("purge_at").GetInt64(), Is.EqualTo(1795000000000L));
                    Assert.That(body.GetProperty("error_reason").GetString(), Is.EqualTo(failed ? "Storage unavailable" : null));
                });
                return ApiTestHttp.Json(HttpStatusCode.OK, """{"status":"OK"}""");
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            await client.ReportEphemeralOfflinePurgeAsync(failed ? null : 1440L, 1795000000000L,
                errorReason: failed ? "Storage unavailable" : null);
        }

        [Test]
        public async Task ReportsSessionWipeWithOpaqueSignatureAndNoSessionAsync()
        {
            const string signature = "server-issued-signature-from-notification";
            using HttpClient http = new HttpClient(new DelegateHttpMessageHandler(async (request, token) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Post));
                Assert.That(request.RequestUri!.AbsolutePath, Is.EqualTo("/chat/api/v4/ephemeral_mode/wipe"));
                Assert.That(request.Headers.Authorization, Is.Null);
                using JsonDocument document = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));
                JsonElement body = document.RootElement;
                Assert.Multiple(() =>
                {
                    Assert.That(body.GetProperty("signature").GetString(), Is.EqualTo(signature));
                    Assert.That(body.GetProperty("wipe_at").GetInt64(), Is.EqualTo(1795000000000L));
                    Assert.That(body.GetProperty("error_reason").ValueKind, Is.EqualTo(JsonValueKind.Null));
                });
                return ApiTestHttp.Json(HttpStatusCode.OK, """{"status":"OK"}""");
            }));
            using MattermostClient client = ApiTestHttp.Client(http);
            await client.ReportEphemeralSessionWipeAsync(signature, wipeAt: 1795000000000L);
        }

        [Test]
        public async Task RejectsIncompleteReportsWithoutSendingRequestAsync()
        {
            using HttpClient http = ApiTestHttp.RejectRequests();
            using MattermostClient client = ApiTestHttp.Client(http);
            await Assert.ThrowsAsync<ArgumentNullException>(() => client.ReportEphemeralCleanupAsync(playbookRunsDeleted: 3));
            await Assert.ThrowsAsync<ArgumentNullException>(() => client.ReportEphemeralCleanupAsync(postsDeleted: 3));
            await Assert.ThrowsAsync<ArgumentNullException>(() => client.ReportEphemeralOfflinePurgeAsync());
            await Assert.ThrowsAsync<ArgumentException>(() => client.ReportEphemeralSessionWipeAsync(" "));
        }
    }
}
