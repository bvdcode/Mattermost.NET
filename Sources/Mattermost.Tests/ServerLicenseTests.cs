using Mattermost.Exceptions;
using Mattermost.Models.Licensing;
using System.Net;
using System.Text.Json;

namespace Mattermost.Tests
{
    internal class ServerLicenseTests
    {
        [TestCase(true, "/license/preview", HttpStatusCode.OK)]
        [TestCase(false, "/license", HttpStatusCode.Created)]
        public async Task SendsSignedLicenseInMultipartAndReadsMetadataAsync(bool preview, string path, HttpStatusCode status)
        {
            byte[] file = [11, 22, 33];
            using HttpClient http = ApiTestHttp.Create(async (request, token) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Post));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo("/chat/api/v4" + path));
                Assert.That(request.Content, Is.TypeOf<MultipartFormDataContent>());
                HttpContent part = ((MultipartFormDataContent)request.Content!).Single();
                Assert.That(part.Headers.ContentDisposition!.Name!.Trim('"'), Is.EqualTo("license"));
                Assert.That(part.Headers.ContentDisposition.FileName!.Trim('"'), Is.EqualTo("fixture.license"));
                Assert.That(part.Headers.ContentType!.MediaType, Is.EqualTo("application/octet-stream"));
                Assert.That(await part.ReadAsByteArrayAsync(token), Is.EqualTo(file));
                return ApiTestHttp.Json(status, """
                    {
                      "id": "license-1",
                      "issued_at": 1500000000000,
                      "starts_at": 1600000000000,
                      "expires_at": 1700000000000,
                      "customer": {"name":"Fixture Org","company":"Fixture Company"},
                      "features": {"users":25,"saml":true},
                      "sku_short_name": "enterprise",
                      "is_trial": true,
                      "is_non_production": true,
                      "limits": {"call_duration":3600},
                      "add_ons": ["example"]
                    }
                    """);
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            ServerLicense license = preview
                ? await client.PreviewServerLicenseAsync(file, " fixture.license ")
                : await client.UploadServerLicenseAsync(file, " fixture.license ");
            Assert.That(license.Id, Is.EqualTo("license-1"));
            Assert.That(license.ExpiresAt, Is.EqualTo(1700000000000L));
            Assert.That(license.Customer!.Company, Is.EqualTo("Fixture Company"));
            Assert.That(license.Features!["users"].GetInt32(), Is.EqualTo(25));
            Assert.That(license.Features["saml"].GetBoolean(), Is.True);
            Assert.That(license.Limits!["call_duration"], Is.EqualTo(3600L));
            Assert.That(license.AddOns, Is.EqualTo(new[] { "example" }));
            Assert.That(license.IsTrial, Is.True);
            Assert.That(license.IsNonProduction, Is.True);
        }

        [TestCase(false)]
        [TestCase(true)]
        public async Task RequestsTrialWithSeparateTermsAndEmailConsentAsync(bool includeContact)
        {
            TrialLicenseContact? contact = includeContact
                ? new TrialLicenseContact
                {
                    Name = " Test Contact ", Email = " person@example.invalid ", CompanyName = " Fixture Company ",
                    CompanyCountry = " US ", CompanySize = " 1-50 "
                }
                : null;
            using HttpClient http = ApiTestHttp.Create(async (request, token) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Post));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo("/chat/api/v4/trial-license"));
                using JsonDocument body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));
                Assert.That(body.RootElement.GetProperty("users").GetInt32(), Is.EqualTo(30));
                Assert.That(body.RootElement.GetProperty("terms_accepted").GetBoolean(), Is.True);
                Assert.That(body.RootElement.GetProperty("receive_emails_accepted").GetBoolean(), Is.False);
                if (includeContact)
                {
                    Assert.That(body.RootElement.GetProperty("contact_name").GetString(), Is.EqualTo("Test Contact"));
                    Assert.That(body.RootElement.GetProperty("contact_email").GetString(), Is.EqualTo("person@example.invalid"));
                    Assert.That(body.RootElement.GetProperty("company_name").GetString(), Is.EqualTo("Fixture Company"));
                    Assert.That(body.RootElement.GetProperty("company_country").GetString(), Is.EqualTo("US"));
                    Assert.That(body.RootElement.GetProperty("company_size").GetString(), Is.EqualTo("1-50"));
                }
                Assert.That(body.RootElement.EnumerateObject().Count(), Is.EqualTo(includeContact ? 8 : 3));
                return ApiTestHttp.Json(HttpStatusCode.OK, """{"status":"OK"}""");
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            await client.RequestTrialLicenseAsync(30, termsAccepted: true, contact: contact);
        }

        [Test]
        public async Task ReadsPreviousTrialAsClientLicenseFieldsAsync()
        {
            using HttpClient http = ApiTestHttp.Create((request, _) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Get));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo("/chat/api/v4/trial-license/prev"));
                return Task.FromResult(ApiTestHttp.Json(HttpStatusCode.OK, """{"IsLicensed":"true","Users":"25"}"""));
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            IDictionary<string, string> previous = await client.GetPreviousTrialLicenseAsync();
            Assert.That(previous["IsLicensed"], Is.EqualTo("true"));
            Assert.That(previous["Users"], Is.EqualTo("25"));
        }

        [TestCase(true, "/upgrade_to_enterprise", HttpStatusCode.Accepted)]
        [TestCase(false, "/license", HttpStatusCode.OK)]
        public async Task RemovesLicenseOrStartsUpgradeWithNoBodyAsync(bool upgrade, string path, HttpStatusCode status)
        {
            using HttpClient http = ApiTestHttp.Create((request, _) =>
            {
                Assert.That(request.Method, Is.EqualTo(upgrade ? HttpMethod.Post : HttpMethod.Delete));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo("/chat/api/v4" + path));
                Assert.That(request.Content, Is.Null);
                return Task.FromResult(ApiTestHttp.Json(status, """{"status":"OK"}"""));
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            if (upgrade)
            {
                await client.StartEnterpriseUpgradeAsync();
            }
            else
            {
                await client.RemoveServerLicenseAsync();
            }
        }

        [Test]
        public async Task PreviewPreservesNativeValidationErrorAsync()
        {
            const string error = """{"id":"api.license.add_license.invalid.app_error","message":"Invalid license"}""";
            using HttpClient http = ApiTestHttp.Create((_, _) => Task.FromResult(ApiTestHttp.Json(HttpStatusCode.BadRequest, error)));
            using MattermostClient client = ApiTestHttp.Client(http);
            MattermostClientException? rejected = await Assert.ThrowsAsync<MattermostClientException>(
                () => client.PreviewServerLicenseAsync([11], "fixture.license"));
            Assert.That(rejected!.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
            Assert.That(rejected.ResponseJson, Is.EqualTo(error));
        }
    }
}
