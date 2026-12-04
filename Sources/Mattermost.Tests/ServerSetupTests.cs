using Mattermost.Exceptions;
using System.Net;
using System.Text.Json;

namespace Mattermost.Tests
{
    internal class ServerSetupTests
    {
        [TestCase(true, false, "/email/test", "EmailSettings", "SMTPServer")]
        [TestCase(true, true, "/email/test", "EmailSettings", "SMTPServer")]
        [TestCase(false, false, "/file/s3_test", "FileSettings", "AmazonS3Endpoint")]
        [TestCase(false, true, "/file/s3_test", "FileSettings", "AmazonS3Endpoint")]
        public async Task ConnectionTestUsesCurrentOrSuppliedSettingsAsync(bool email, bool supplied, string route,
            string section, string setting)
        {
            using JsonDocument json = JsonDocument.Parse("{\"" + setting + "\":\"fixture.example.invalid\"}");
            IDictionary<string, JsonElement>? configuration = supplied
                ? new Dictionary<string, JsonElement> { [section] = json.RootElement }
                : null;
            using HttpClient http = ApiTestHttp.Create(async (request, token) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Post));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo("/chat/api/v4" + route));
                if (supplied)
                {
                    using JsonDocument body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));
                    Assert.That(body.RootElement.GetProperty(section).GetProperty(setting).GetString(), Is.EqualTo("fixture.example.invalid"));
                }
                else
                {
                    Assert.That(request.Content, Is.Null);
                }
                return ApiTestHttp.Json(HttpStatusCode.OK, """{"status":"OK"}""");
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            if (email)
            {
                await client.SendTestEmailAsync(configuration);
            }
            else
            {
                await client.TestS3ConnectionAsync(configuration);
            }
        }

        [Test]
        public async Task ConfigMigrationUsesNativePathsAndNoSessionAsync()
        {
            const string source = "/fixture/old config.json";
            const string destination = "/fixture/new config.json";
            using HttpClient http = new HttpClient(new DelegateHttpMessageHandler(async (request, token) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Post));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo("/chat/api/v4/config/migrate"));
                Assert.That(request.Headers.Authorization, Is.Null);
                using JsonDocument body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));
                Assert.That(body.RootElement.GetProperty("from").GetString(), Is.EqualTo(source));
                Assert.That(body.RootElement.GetProperty("to").GetString(), Is.EqualTo(destination));
                return ApiTestHttp.Json(HttpStatusCode.OK, """{"status":"OK"}""");
            }));
            using MattermostClient client = ApiTestHttp.Client(http);
            await client.MigrateServerConfigAsync(source, destination);
        }

        [TestCase(false)]
        [TestCase(true)]
        public async Task CompletesOnboardingWithOptionalNativeFieldsAsync(bool withOptions)
        {
            using HttpClient http = ApiTestHttp.Create(async (request, token) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Post));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo("/chat/api/v4/system/onboarding/complete"));
                using JsonDocument body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));
                if (withOptions)
                {
                    Assert.That(body.RootElement.GetProperty("organization").GetString(), Is.EqualTo("Fixture organization"));
                    Assert.That(body.RootElement.GetProperty("install_plugins")[0].GetString(), Is.EqualTo("example.fixture"));
                }
                else
                {
                    Assert.That(body.RootElement.EnumerateObject().Count(), Is.Zero);
                }
                return ApiTestHttp.Json(HttpStatusCode.OK, """{"status":"OK"}""");
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            if (withOptions)
            {
                await client.CompleteFirstAdminOnboardingAsync(" Fixture organization ", [" example.fixture "]);
            }
            else
            {
                await client.CompleteFirstAdminOnboardingAsync();
            }
        }

        [Test]
        public async Task UploadsAuditCertificateAsMultipartAsync()
        {
            byte[] certificate = [11, 22, 33];
            using HttpClient http = ApiTestHttp.Create(async (request, token) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Post));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo("/chat/api/v4/audit_logs/certificate"));
                Assert.That(request.Content, Is.TypeOf<MultipartFormDataContent>());
                HttpContent part = ((MultipartFormDataContent)request.Content!).Single();
                Assert.That(part.Headers.ContentDisposition!.Name!.Trim('"'), Is.EqualTo("certificate"));
                Assert.That(part.Headers.ContentDisposition.FileName!.Trim('"'), Is.EqualTo("audit.pem"));
                Assert.That(await part.ReadAsByteArrayAsync(token), Is.EqualTo(certificate));
                return ApiTestHttp.Json(HttpStatusCode.OK, """{"status":"OK"}""");
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            await client.UploadAuditLogCertificateAsync(certificate, " audit.pem ");
        }

        [TestCase(false, "/restart")]
        [TestCase(true, "/audit_logs/certificate")]
        public async Task RestartAndCertificateDeletionPreserveServerErrorAsync(bool certificate, string route)
        {
            using HttpClient http = ApiTestHttp.Create((request, _) =>
            {
                Assert.That(request.Method, Is.EqualTo(certificate ? HttpMethod.Delete : HttpMethod.Post));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo("/chat/api/v4" + route));
                Assert.That(request.Content, Is.Null);
                return Task.FromResult(ApiTestHttp.Json(HttpStatusCode.Forbidden, """{"id":"permission.fixture"}"""));
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            MattermostClientException? error = await Assert.ThrowsAsync<MattermostClientException>(() => certificate
                ? client.DeleteAuditLogCertificateAsync()
                : client.RestartServerAsync());
            Assert.That(error!.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        }
    }
}
