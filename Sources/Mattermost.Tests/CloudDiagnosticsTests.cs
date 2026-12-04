using Mattermost.Exceptions;
using Mattermost.Models.Cloud;
using System.Net;
using System.Text.Json;

namespace Mattermost.Tests
{
    internal class CloudDiagnosticsTests
    {
        [TestCase("available", true)]
        [TestCase("unavailable", false)]
        public async Task ChecksCwsConnectivityWithoutUserAuthenticationAsync(string status, bool expected)
        {
            using HttpClient http = new HttpClient(new DelegateHttpMessageHandler((request, _) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Get));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo("/chat/api/v4/cloud/check-cws-connection"));
                Assert.That(request.Headers.Authorization, Is.Null);
                return Task.FromResult(ApiTestHttp.Json(HttpStatusCode.OK, JsonSerializer.Serialize(new { status })));
            }));
            using MattermostClient client = ApiTestHttp.Client(http);
            Assert.That(await client.CheckCwsConnectionAsync(), Is.EqualTo(expected));
        }

        [Test]
        public async Task HostedSignupPreservesNativeUnavailableStatusAsync()
        {
            using HttpClient http = ApiTestHttp.Create((request, _) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Get));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo("/chat/api/v4/hosted_customer/signup_available"));
                return Task.FromResult(ApiTestHttp.Json(HttpStatusCode.NotImplemented,
                    """{"id":"api.server.hosted_signup_unavailable.error","message":"Hosted signup unavailable"}"""));
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            MattermostClientException? error = await Assert.ThrowsAsync<MattermostClientException>(() => client.CheckHostedCustomerSignupAsync());
            Assert.That(error!.StatusCode, Is.EqualTo(HttpStatusCode.NotImplemented));
        }

        [TestCase(false, true)]
        [TestCase(true, false)]
        public async Task ValidatesBusinessOrWorkspaceEmailWithNativeRequestAsync(bool workspace, bool valid)
        {
            using HttpClient http = ApiTestHttp.Create(async (request, token) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Post));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo(workspace
                    ? "/chat/api/v4/cloud/validate-workspace-business-email" : "/chat/api/v4/cloud/validate-business-email"));
                if (workspace)
                {
                    Assert.That(request.Content, Is.Null);
                }
                else
                {
                    using JsonDocument body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));
                    Assert.That(body.RootElement.GetProperty("email").GetString(), Is.EqualTo("fixture@example.invalid"));
                }
                return ApiTestHttp.Json(HttpStatusCode.OK, JsonSerializer.Serialize(new { is_valid = valid }));
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            bool result = workspace ? await client.ValidateCloudWorkspaceBusinessEmailAsync() :
                await client.ValidateCloudBusinessEmailAsync(" fixture@example.invalid ");
            Assert.That(result, Is.EqualTo(valid));
        }

        [Test]
        public async Task BusinessEmailValidationRejectsMultipleJsonValuesAsync()
        {
            using HttpClient http = ApiTestHttp.Create((_, _) => Task.FromResult(ApiTestHttp.Json(HttpStatusCode.OK, """
                {"is_valid":false}
                {"id":"api.cloud.request_error","status_code":403}
                """)));
            using MattermostClient client = ApiTestHttp.Client(http);
            await Assert.ThrowsAsync<JsonException>(() => client.ValidateCloudBusinessEmailAsync("fixture@example.invalid"));
        }

        [Test]
        public async Task ReadsPreviewDescriptorsUsingNativeCasingAsync()
        {
            using HttpClient http = ApiTestHttp.Create((request, _) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Get));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo("/chat/api/v4/cloud/preview/modal_data"));
                return Task.FromResult(ApiTestHttp.Json(HttpStatusCode.OK, """
                    [{"skuLabel":{"id":"fixture.sku","defaultMessage":"Fixture SKU"},"title":{"id":"fixture.title",
                      "defaultMessage":"Preview","values":{"count":2}},"videoUrl":"https://example.invalid/fixture.mp4",
                      "videoPoster":"https://example.invalid/preview.png","useCase":"fixture"}]
                    """));
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            CloudPreviewModal modal = (await client.GetCloudPreviewModalDataAsync()).Single();
            Assert.That(modal.SkuLabel?.DefaultMessage, Is.EqualTo("Fixture SKU"));
            Assert.That(modal.Title!.Values!["count"].GetInt32(), Is.EqualTo(2));
            Assert.That(modal.VideoPoster, Is.EqualTo("https://example.invalid/preview.png"));
        }

        [Test]
        public async Task ReadsInstallationWithItsNativeAllowedRangesAsync()
        {
            using HttpClient http = ApiTestHttp.Create((request, _) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Get));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo("/chat/api/v4/cloud/installation"));
                return Task.FromResult(ApiTestHttp.Json(HttpStatusCode.OK,
                    """{"id":"fixture","state":"stable","allowed_ip_ranges":[{"cidr_block":"192.0.2.0/24","enabled":true}]}"""));
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            CloudInstallation installation = await client.GetCloudInstallationAsync();
            Assert.That(installation.Id, Is.EqualTo("fixture"));
            Assert.That(installation.State, Is.EqualTo("stable"));
            Assert.That(installation.AllowedIpRanges!.Single().CidrBlock, Is.EqualTo("192.0.2.0/24"));
        }
    }
}
