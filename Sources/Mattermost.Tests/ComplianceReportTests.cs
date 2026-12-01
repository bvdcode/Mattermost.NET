using Mattermost.Exceptions;
using Mattermost.Models.Compliance;
using System.Net;
using System.Text.Json;

namespace Mattermost.Tests
{
    [TestFixture]
    internal class ComplianceReportTests
    {
        private const string Reports = "/chat/api/v4/compliance/reports";
        private const string Report = "{\"id\":\"report/1\",\"create_at\":4200000000010,\"user_id\":\"user-1\",\"status\":\"finished\","
            + "\"count\":42,\"desc\":\"Audit\",\"type\":\"adhoc\",\"start_at\":4200000000000,\"end_at\":4200000000001,"
            + "\"keywords\":\"test\",\"emails\":\"user@example.org\"}";

        [Test]
        public async Task Create_UsesNativeReportWindowAndFilters()
        {
            using HttpClient http = ApiTestHttp.Create(async (request, token) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Post));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo(Reports));
                using JsonDocument body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));
                Assert.That(body.RootElement.GetProperty("desc").GetString(), Is.EqualTo("Audit"));
                Assert.That(body.RootElement.GetProperty("start_at").GetInt64(), Is.EqualTo(4200000000000));
                Assert.That(body.RootElement.GetProperty("end_at").GetInt64(), Is.EqualTo(4200000000001));
                Assert.That(body.RootElement.GetProperty("keywords").GetString(), Is.EqualTo("test"));
                Assert.That(body.RootElement.GetProperty("emails").GetString(), Is.EqualTo("user@example.org"));
                Assert.That(body.RootElement.EnumerateObject().Count(), Is.EqualTo(5));
                return ApiTestHttp.Json(HttpStatusCode.Created, Report);
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            ComplianceReport report = await client.CreateComplianceReportAsync("Audit", 4200000000000, 4200000000001, "test", "user@example.org");
            Assert.That(report.Description, Is.EqualTo("Audit"));
            Assert.That(report.UserId, Is.EqualTo("user-1"));
            Assert.That(report.Count, Is.EqualTo(42));
            Assert.That(report.CreatedAt, Is.EqualTo(4200000000010));
        }

        [TestCase(false, "/report%2F1")]
        [TestCase(true, "?page=2&per_page=3")]
        public async Task Read_UsesTheNativeRoutes(bool list, string suffix)
        {
            using HttpClient http = ApiTestHttp.Create((request, _) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Get));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo(Reports + suffix));
                return Task.FromResult(ApiTestHttp.Json(HttpStatusCode.OK, list ? "[" + Report + "]" : Report));
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            ComplianceReport report = list ? (await client.GetComplianceReportsAsync(2, 3)).Single() : await client.GetComplianceReportAsync(" report/1 ");
            Assert.That(report.Id, Is.EqualTo("report/1"));
            Assert.That(report.Status, Is.EqualTo("finished"));
        }

        [Test]
        public async Task Download_ReturnsArchiveBytes()
        {
            byte[] bytes = { 80, 75, 3, 4, 255 };
            using HttpClient http = ApiTestHttp.Create((request, _) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Get));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo(Reports + "/report%2F1/download"));
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(bytes) });
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            Assert.That(await client.DownloadComplianceReportAsync("report/1"), Is.EqualTo(bytes));
        }

        [Test]
        public async Task Download_PreservesPermissionErrors()
        {
            using HttpClient http = ApiTestHttp.Create((_, _) => Task.FromResult(ApiTestHttp.Json(HttpStatusCode.Forbidden,
                "{\"message\":\"Access denied.\"}")));
            using MattermostClient client = ApiTestHttp.Client(http);
            MattermostClientException? error = await Assert.ThrowsAsync<MattermostClientException>(() => client.DownloadComplianceReportAsync("report-1"));
            Assert.That(error!.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
            Assert.That(error.Message, Is.EqualTo("Access denied."));
        }
    }
}
