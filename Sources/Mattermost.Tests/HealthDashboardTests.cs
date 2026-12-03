using Mattermost.Enums;
using Mattermost.Models.Health;
using System.Net;

namespace Mattermost.Tests
{
    [TestFixture]
    internal class HealthDashboardTests
    {
        private const string Fingerprint = "0123456789abcdef0123456789abcdef";
        private const string Route = "/chat/api/v4/health/findings";
        private const string Response = "{\"evaluated_at\":4200000000001,\"findings\":[{\"fingerprint\":\"" + Fingerprint +
            "\",\"code\":\"rule\",\"area\":\"database\",\"severity\":\"warning\",\"state\":\"recovered\",\"details\":{\"last_result\":\"plain text\"}," +
            "\"title\":\"Localized title\",\"remediation\":\"Check the configuration\",\"message\":\"Localized message\",\"first_seen_at\":4200000000000," +
            "\"last_seen_at\":4200000000001,\"state_since\":4200000000001,\"muted_at\":4200000000002,\"muted_by\":\"admin\"}]}";

        [TestCase(HealthFindingMuteFilter.Unmuted, "")]
        [TestCase(HealthFindingMuteFilter.All, "?muted=included")]
        [TestCase(HealthFindingMuteFilter.Muted, "?muted=only")]
        public async Task GetFindings_UsesNativeMuteFilterAndReadsRenderedFinding(HealthFindingMuteFilter filter, string query)
        {
            using HttpClient http = ApiTestHttp.Create((request, _) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Get));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo(Route + query));
                Assert.That(request.Content, Is.Null);
                return Task.FromResult(ApiTestHttp.Json(HttpStatusCode.OK, Response));
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            HealthFindingList response = await client.GetHealthFindingsAsync(filter);
            HealthFinding result = response.Findings.Single();
            Assert.That(response.EvaluatedAt, Is.EqualTo(4200000000001));
            Assert.That(result.Fingerprint, Is.EqualTo(Fingerprint));
            Assert.That(result.MutedAt, Is.EqualTo(4200000000002));
            Assert.That(result.Details!["last_result"], Is.EqualTo("plain text"));
            Assert.That(result.Title, Is.EqualTo("Localized title"));
        }

        [TestCase(false, "POST")]
        [TestCase(true, "DELETE")]
        public async Task ChangeMute_UsesServerFingerprintAndSendsNoBody(bool unmute, string method)
        {
            using HttpClient http = ApiTestHttp.Create((request, _) =>
            {
                Assert.That(request.Method.Method, Is.EqualTo(method));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo(Route + "/" + Fingerprint + "/mute"));
                Assert.That(request.Content, Is.Null);
                return Task.FromResult(ApiTestHttp.Json(HttpStatusCode.OK, "{\"status\":\"OK\"}"));
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            if (unmute) { await client.UnmuteHealthFindingAsync(Fingerprint); }
            else { await client.MuteHealthFindingAsync(Fingerprint); }
        }

        [Test]
        public async Task InvalidFilterAndFingerprint_FailBeforeHttp()
        {
            using HttpClient http = ApiTestHttp.RejectRequests();
            using MattermostClient client = ApiTestHttp.Client(http);
            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => client.GetHealthFindingsAsync((HealthFindingMuteFilter)42));
            await Assert.ThrowsAsync<ArgumentException>(() => client.MuteHealthFindingAsync(Fingerprint.ToUpperInvariant()));
            await Assert.ThrowsAsync<ArgumentException>(() => client.UnmuteHealthFindingAsync("invalid"));
        }
    }
}
