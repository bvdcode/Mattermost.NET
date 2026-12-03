using Mattermost.Enums;
using Mattermost.Exceptions;
using Mattermost.Models.Groups;
using Mattermost.Models.Ldap;
using System.Net;
using System.Text.Json;

namespace Mattermost.Tests
{
    [TestFixture]
    internal class LdapAdministrationTests
    {
        private const string Route = "/chat/api/v4/ldap";
        private const string Status = "{\"status\":\"OK\"}";
        private const string Settings = "{\"LdapServer\":\"ldap.example\",\"LdapPort\":636,\"ConnectionSecurity\":\"TLS\"}";

        [TestCase("sync")]
        [TestCase("test")]
        [TestCase("users/user-1/group_sync_memberships")]
        public async Task StatusOperations_UseNativePostWithoutABody(string path)
        {
            using HttpClient http = ApiTestHttp.Create((request, _) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Post));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo(Route + "/" + path));
                Assert.That(request.Content, Is.Null);
                return Task.FromResult(ApiTestHttp.Json(HttpStatusCode.OK, Status));
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            await (path switch
            {
                "sync" => client.SyncLdapAsync(),
                "test" => client.TestLdapConfigurationAsync(),
                "users/user-1/group_sync_memberships" => client.CreateLdapGroupSyncMembershipsAsync("user-1"),
                _ => throw new ArgumentOutOfRangeException(nameof(path))
            });
        }

        [Test]
        public async Task TestConnection_SendsTheSettingsObjectWithoutTheSectionName()
        {
            using HttpClient http = ApiTestHttp.Create(async (request, _) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Post));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo(Route + "/test_connection"));
                Assert.That(await request.Content!.ReadAsStringAsync(), Is.EqualTo(Settings));
                return ApiTestHttp.Json(HttpStatusCode.OK, Status);
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            using JsonDocument settings = JsonDocument.Parse(Settings);
            await client.TestLdapConnectionAsync(settings.RootElement);
        }

        [TestCase(LdapDiagnosticTest.Filters, "filters")]
        [TestCase(LdapDiagnosticTest.Attributes, "attributes")]
        [TestCase(LdapDiagnosticTest.GroupAttributes, "group_attributes")]
        public async Task TestDiagnostics_UsesNativeTestNameAndReturnsSamples(LdapDiagnosticTest test, string query)
        {
            using HttpClient http = ApiTestHttp.Create(async (request, _) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Post));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo(Route + "/test_diagnostics?test=" + query));
                Assert.That(await request.Content!.ReadAsStringAsync(), Is.EqualTo(Settings));
                return ApiTestHttp.Json(HttpStatusCode.OK,
                    "[{\"test_name\":\"Email Attribute\",\"test_value\":\"mail\",\"total_count\":5,\"entries_with_value\":4,\"error\":\"\"," +
                    "\"sample_results\":[{\"dn\":\"cn=example,dc=example\",\"email\":\"member@example.com\",\"available_attributes\":{\"mail\":\"member@example.com\"}}]}]");
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            using JsonDocument settings = JsonDocument.Parse(Settings);
            LdapDiagnosticResult result = (await client.TestLdapDiagnosticsAsync(test, settings.RootElement)).Single();
            Assert.That(result.TestValue, Is.EqualTo("mail"));
            Assert.That(result.EntriesWithValue, Is.EqualTo(4));
            LdapSampleEntry sample = result.SampleResults!.Single();
            Assert.That(sample.DistinguishedName, Is.EqualTo("cn=example,dc=example"));
            Assert.That(sample.AvailableAttributes!["mail"], Is.EqualTo(sample.Email));
        }

        [Test]
        public async Task MigrateId_UsesTheNativeCamelCaseField()
        {
            using HttpClient http = ApiTestHttp.Create(async (request, _) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Post));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo(Route + "/migrateid"));
                Assert.That(await request.Content!.ReadAsStringAsync(), Is.EqualTo("{\"toAttribute\":\"entryUUID\"}"));
                return ApiTestHttp.Json(HttpStatusCode.OK, Status);
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            await client.MigrateLdapIdAsync(" entryUUID ");
        }

        [TestCase(true, "private")]
        [TestCase(false, "public")]
        public async Task SetCertificate_UsesCertificateFilePart(bool privateKey, string path)
        {
            byte[] bytes = [0, 17, 255];
            using HttpClient http = ApiTestHttp.Create(async (request, _) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Post));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo(Route + "/certificate/" + path));
                HttpContent part = ((MultipartFormDataContent)request.Content!).Single();
                Assert.That(part.Headers.ContentDisposition!.Name!.Trim('"'), Is.EqualTo("certificate"));
                Assert.That(part.Headers.ContentDisposition.FileName!.Trim('"'), Is.EqualTo("ldap.pem"));
                Assert.That(await part.ReadAsByteArrayAsync(), Is.EqualTo(bytes));
                return ApiTestHttp.Json(HttpStatusCode.OK, Status);
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            if (privateKey) { await client.SetLdapPrivateKeyAsync(bytes, "ldap.pem"); }
            else { await client.SetLdapPublicCertificateAsync(bytes, "ldap.pem"); }
        }

        [TestCase(true, "private")]
        [TestCase(false, "public")]
        public async Task DeleteCertificate_UsesNativeSubroute(bool privateKey, string path)
        {
            using HttpClient http = ApiTestHttp.Create((request, _) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Delete));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo(Route + "/certificate/" + path));
                Assert.That(request.Content, Is.Null);
                return Task.FromResult(ApiTestHttp.Json(HttpStatusCode.OK, Status));
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            if (privateKey) { await client.DeleteLdapPrivateKeyAsync(); }
            else { await client.DeleteLdapPublicCertificateAsync(); }
        }

        [Test]
        public async Task GetGroups_UsesThreeStateFiltersAndReadsThePagedEnvelope()
        {
            using HttpClient http = ApiTestHttp.Create((request, _) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Get));
                Assert.That(request.RequestUri!.PathAndQuery,
                    Is.EqualTo(Route + "/groups?page=1&per_page=25&q=R%26D&is_linked=true&is_configured=false"));
                return Task.FromResult(ApiTestHttp.Json(HttpStatusCode.OK, "{\"count\":18,\"groups\":[{\"name\":\"R&D\"," +
                    "\"primary_key\":\"ldap-1\",\"mattermost_group_id\":\"mattermost-1\",\"has_syncables\":false}," +
                    "{\"name\":\"Other\",\"primary_key\":\"ldap-2\",\"mattermost_group_id\":null,\"has_syncables\":null}]}"));
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            LdapGroupPage result = await client.GetLdapGroupsAsync(page: 1, perPage: 25, query: " R&D ", isLinked: true, isConfigured: false);
            Assert.That(result.TotalCount, Is.EqualTo(18));
            Assert.That(result.Groups[0].RemoteId, Is.EqualTo("ldap-1"));
            Assert.That(result.Groups[0].MattermostGroupId, Is.EqualTo("mattermost-1"));
            Assert.That(result.Groups[0].HasSyncables, Is.False);
            Assert.That(result.Groups[1].MattermostGroupId, Is.Null);
            Assert.That(result.Groups[1].HasSyncables, Is.Null);
        }

        [TestCase(HttpStatusCode.Created)]
        [TestCase(HttpStatusCode.OK)]
        public async Task LinkGroup_ReturnsTheMattermostGroupOnCreateOrRelink(HttpStatusCode status)
        {
            using HttpClient http = ApiTestHttp.Create((request, _) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Post));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo(Route + "/groups/ldap%20%2B%201/link"));
                Assert.That(request.Content, Is.Null);
                return Task.FromResult(ApiTestHttp.Json(status,
                    "{\"id\":\"group-1\",\"remote_id\":\"ldap + 1\",\"source\":\"ldap\"}"));
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            Group result = await client.LinkLdapGroupAsync(" ldap + 1 ");
            Assert.That(result.Id, Is.EqualTo("group-1"));
            Assert.That(result.RemoteId, Is.EqualTo("ldap + 1"));
        }

        [Test]
        public async Task UnlinkGroup_UsesDeleteAndPreservesLicenseError()
        {
            const string body = "{\"id\":\"api.ldap_groups.license_error\",\"message\":\"LDAP groups are not available\"}";
            using HttpClient http = ApiTestHttp.Create((request, _) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Delete));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo(Route + "/groups/ldap-1/link"));
                Assert.That(request.Content, Is.Null);
                return Task.FromResult(ApiTestHttp.Json(HttpStatusCode.NotImplemented, body));
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            MattermostClientException? error = await Assert.ThrowsAsync<MattermostClientException>(() => client.UnlinkLdapGroupAsync("ldap-1"));
            Assert.That(error, Is.Not.Null);
            Assert.That(error.StatusCode, Is.EqualTo(HttpStatusCode.NotImplemented));
            Assert.That(error.ResponseJson, Is.EqualTo(body));
        }

        [Test]
        public async Task InvalidSettingsOrDiagnostic_DoNotSendRequests()
        {
            using HttpClient http = ApiTestHttp.RejectRequests();
            using MattermostClient client = ApiTestHttp.Client(http);
            using JsonDocument wrapper = JsonDocument.Parse("{\"LdapSettings\":{}}");
            using JsonDocument settings = JsonDocument.Parse(Settings);
            await Assert.ThrowsAsync<ArgumentException>(() => client.TestLdapConnectionAsync(wrapper.RootElement));
            await Assert.ThrowsAsync<ArgumentException>(() => client.TestLdapConnectionAsync(default));
            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => client.TestLdapDiagnosticsAsync((LdapDiagnosticTest)42, settings.RootElement));
        }
    }
}
