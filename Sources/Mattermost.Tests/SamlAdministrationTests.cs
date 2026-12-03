using Mattermost.Exceptions;
using Mattermost.Models.Saml;
using System.Net;
using System.Text;
using System.Text.Json;

namespace Mattermost.Tests
{
    [TestFixture]
    internal class SamlAdministrationTests
    {
        private const string Route = "/chat/api/v4/saml";
        private const string Ok = "{\"status\":\"OK\"}";

        [Test]
        public async Task GetMetadata_ReturnsXmlWithoutSendingAuthorization()
        {
            byte[] xml = Encoding.UTF8.GetBytes("<EntityDescriptor entityID=\"example\" />");
            using HttpClient http = new HttpClient(new DelegateHttpMessageHandler((request, _) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Get));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo(Route + "/metadata"));
                Assert.That(request.Headers.Authorization, Is.Null);
                ByteArrayContent content = new ByteArrayContent(xml);
                content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("application/xml");
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = content });
            }));
            using MattermostClient client = ApiTestHttp.Client(http);
            Assert.That(await client.GetSamlMetadataAsync(), Is.EqualTo(xml));
        }

        [Test]
        public async Task GetIdentityProviderMetadata_PostsTheUrlAndDeserializesNativeFields()
        {
            using HttpClient http = ApiTestHttp.Create(async (request, _) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Post));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo(Route + "/metadatafromidp"));
                Assert.That(await request.Content!.ReadAsStringAsync(), Is.EqualTo("{\"saml_metadata_url\":\"https://idp.example/metadata\"}"));
                return ApiTestHttp.Json(HttpStatusCode.OK,
                    "{\"idp_descriptor_url\":\"urn:example:identity\",\"idp_url\":\"https://idp.example/sso\",\"idp_public_certificate\":\"Y2VydA==\"}");
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            SamlIdentityProviderMetadata result = await client.GetSamlIdentityProviderMetadataAsync(" https://idp.example/metadata ");
            Assert.That(result.DescriptorUrl, Is.EqualTo("urn:example:identity"));
            Assert.That(result.Url, Is.EqualTo("https://idp.example/sso"));
            Assert.That(result.PublicCertificate, Is.EqualTo("Y2VydA=="));
        }

        [Test]
        public async Task GetCertificateStatus_ReadsPresenceFlags()
        {
            using HttpClient http = ApiTestHttp.Create((request, _) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Get));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo(Route + "/certificate/status"));
                return Task.FromResult(ApiTestHttp.Json(HttpStatusCode.OK,
                    "{\"idp_certificate_file\":true,\"private_key_file\":false,\"public_certificate_file\":true}"));
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            SamlCertificateStatus result = await client.GetSamlCertificateStatusAsync();
            Assert.That(result.HasIdentityProviderCertificate, Is.True);
            Assert.That(result.HasPrivateKey, Is.False);
            Assert.That(result.HasPublicCertificate, Is.True);
        }

        [TestCase("public")]
        [TestCase("private")]
        [TestCase("idp")]
        public async Task SetCertificate_UploadsRawBytesInCertificatePart(string kind)
        {
            byte[] bytes = [7, 19, 0, 255];
            using HttpClient http = ApiTestHttp.Create(async (request, _) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Post));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo(Route + "/certificate/" + kind));
                Assert.That(request.Content!.Headers.ContentType!.MediaType, Is.EqualTo("multipart/form-data"));
                HttpContent part = ((MultipartFormDataContent)request.Content).Single();
                Assert.That(part.Headers.ContentDisposition!.Name!.Trim('"'), Is.EqualTo("certificate"));
                Assert.That(part.Headers.ContentDisposition.FileName!.Trim('"'), Is.EqualTo("auth.pem"));
                Assert.That(await part.ReadAsByteArrayAsync(), Is.EqualTo(bytes));
                return ApiTestHttp.Json(HttpStatusCode.OK, Ok);
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            await (kind switch
            {
                "public" => client.SetSamlPublicCertificateAsync(bytes, " auth.pem "),
                "private" => client.SetSamlPrivateKeyAsync(bytes, " auth.pem "),
                "idp" => client.SetSamlIdentityProviderCertificateAsync(bytes, " auth.pem "),
                _ => throw new ArgumentOutOfRangeException(nameof(kind))
            });
        }

        [TestCase("public")]
        [TestCase("private")]
        [TestCase("idp")]
        public async Task DeleteCertificate_UsesNativeSubrouteWithoutABody(string kind)
        {
            using HttpClient http = ApiTestHttp.Create((request, _) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Delete));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo(Route + "/certificate/" + kind));
                Assert.That(request.Content, Is.Null);
                return Task.FromResult(ApiTestHttp.Json(HttpStatusCode.OK, Ok));
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            await (kind switch
            {
                "public" => client.DeleteSamlPublicCertificateAsync(),
                "private" => client.DeleteSamlPrivateKeyAsync(),
                "idp" => client.DeleteSamlIdentityProviderCertificateAsync(),
                _ => throw new ArgumentOutOfRangeException(nameof(kind))
            });
        }

        [TestCase(true)]
        [TestCase(false)]
        public async Task ResetAuthData_SendsExplicitDryRunAndScope(bool dryRun)
        {
            using HttpClient http = ApiTestHttp.Create(async (request, _) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Post));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo(Route + "/reset_auth_data"));
                using JsonDocument body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync());
                Assert.That(body.RootElement.GetProperty("dry_run").GetBoolean(), Is.EqualTo(dryRun));
                Assert.That(body.RootElement.GetProperty("include_deleted").GetBoolean(), Is.False);
                if (dryRun) { Assert.That(body.RootElement.GetProperty("user_ids").ValueKind, Is.EqualTo(JsonValueKind.Null)); }
                else { Assert.That(body.RootElement.GetProperty("user_ids")[0].GetString(), Is.EqualTo("user-id")); }
                return ApiTestHttp.Json(HttpStatusCode.OK, "{\"num_affected\":3}");
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            Assert.That(await client.ResetSamlAuthDataToEmailAsync(dryRun, dryRun ? null : new[] { " user-id " }), Is.EqualTo(3));
        }

        [Test]
        public async Task InvalidInputs_DoNotSendRequestsOrExpandToAllUsers()
        {
            using HttpClient http = ApiTestHttp.RejectRequests();
            using MattermostClient client = ApiTestHttp.Client(http);
            await Assert.ThrowsAsync<ArgumentException>(() => client.ResetSamlAuthDataToEmailAsync(false, Array.Empty<string>()));
            await Assert.ThrowsAsync<ArgumentException>(() => client.GetSamlIdentityProviderMetadataAsync("file:///metadata.xml"));
            await Assert.ThrowsAsync<ArgumentException>(() => client.SetSamlPublicCertificateAsync(Array.Empty<byte>(), "auth.pem"));
        }

        [Test]
        public async Task Upload_PreservesNativeError()
        {
            const string errorBody = "{\"id\":\"api.admin.saml.not_available.app_error\",\"message\":\"SAML is not available\"}";
            using HttpClient http = ApiTestHttp.Create((_, _) =>
                Task.FromResult(ApiTestHttp.Json(HttpStatusCode.NotImplemented, errorBody)));
            using MattermostClient client = ApiTestHttp.Client(http);
            MattermostClientException? error = await Assert.ThrowsAsync<MattermostClientException>(() =>
                client.SetSamlPublicCertificateAsync(new byte[] { 7 }, "auth.pem"));
            Assert.That(error, Is.Not.Null);
            Assert.That(error.StatusCode, Is.EqualTo(HttpStatusCode.NotImplemented));
            Assert.That(error.ResponseJson, Is.EqualTo(errorBody));
            Assert.That(error.RequestMethod, Is.EqualTo("POST"));
        }
    }
}
