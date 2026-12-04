using System.Net;
using System.Text.Json;

namespace Mattermost.Tests
{
    internal class UserAdministrationTests
    {
        [Test]
        public async Task PermanentDeletionUsesOnlyTheLocalRouteWithoutSessionAsync()
        {
            using HttpClient http = new HttpClient(new DelegateHttpMessageHandler((request, _) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Delete));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo("/chat/api/v4/users"));
                Assert.That(request.Headers.Authorization, Is.Null);
                Assert.That(request.Content, Is.Null);
                return Task.FromResult(ApiTestHttp.Json(HttpStatusCode.OK, """{"status":"OK"}"""));
            }));
            using MattermostClient client = ApiTestHttp.Client(http);
            await client.PermanentlyDeleteAllUsersAsync();
        }

        [Test]
        public async Task RevokesAllSessionsUsingServerWideRouteAsync()
        {
            using HttpClient http = ApiTestHttp.Create((request, _) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Post));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo("/chat/api/v4/users/sessions/revoke/all"));
                Assert.That(request.Content, Is.Null);
                return Task.FromResult(ApiTestHttp.Json(HttpStatusCode.OK, """{"status":"OK"}"""));
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            await client.RevokeSessionsFromAllUsersAsync();
        }

        [Test]
        public async Task ReturnsNativeRevokedTokenCountAsync()
        {
            using HttpClient http = ApiTestHttp.Create((request, _) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Post));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo("/chat/api/v4/users/tokens/non_compliant/revoke"));
                Assert.That(request.Content, Is.Null);
                return Task.FromResult(ApiTestHttp.Json(HttpStatusCode.OK, """{"count":3000000000}"""));
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            Assert.That(await client.RevokeNonCompliantUserAccessTokensAsync(), Is.EqualTo(3000000000L));
        }

        [TestCase(false)]
        [TestCase(true)]
        public async Task TriggersOnlyTheSelectedNotificationQueueAsync(bool trial)
        {
            using HttpClient http = ApiTestHttp.Create(async (request, token) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Post));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo("/chat/api/v4/users/trigger-notify-admin-posts"));
                using JsonDocument body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));
                Assert.That(body.RootElement.GetProperty("trial_notification").GetBoolean(), Is.EqualTo(trial));
                Assert.That(body.RootElement.EnumerateObject().Count(), Is.EqualTo(1));
                return ApiTestHttp.Json(HttpStatusCode.OK, """{"status":"OK"}""");
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            await client.TriggerNotifyAdminPostsAsync(trial);
        }

        [Test]
        public async Task LdapMigrationUsesNativeMatchingModeAsync()
        {
            using HttpClient http = ApiTestHttp.Create(async (request, token) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Post));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo("/chat/api/v4/users/migrate_auth/ldap"));
                using JsonDocument body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));
                Assert.That(body.RootElement.GetProperty("from").GetString(), Is.EqualTo("email"));
                Assert.That(body.RootElement.GetProperty("match_field").GetString(), Is.EqualTo("username"));
                Assert.That(body.RootElement.GetProperty("force").GetBoolean(), Is.False);
                return ApiTestHttp.Json(HttpStatusCode.OK, """{"status":"OK"}""");
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            await client.MigrateAuthToLdapAsync(" email ", " username ");
        }

        [TestCase(false)]
        [TestCase(true)]
        public async Task SamlMigrationUsesExplicitMapOrAutomaticMatchingAsync(bool auto)
        {
            Dictionary<string, string> matches = new Dictionary<string, string>();
            if (!auto)
            {
                matches.Add("fixture-user", "user@example.invalid");
            }
            using HttpClient http = ApiTestHttp.Create(async (request, token) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Post));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo("/chat/api/v4/users/migrate_auth/saml"));
                using JsonDocument body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));
                Assert.That(body.RootElement.GetProperty("from").GetString(), Is.EqualTo("ldap"));
                Assert.That(body.RootElement.GetProperty("auto").GetBoolean(), Is.EqualTo(auto));
                JsonElement mapping = body.RootElement.GetProperty("matches");
                if (auto)
                {
                    Assert.That(mapping.EnumerateObject().Count(), Is.Zero);
                }
                else
                {
                    Assert.That(mapping.GetProperty("fixture-user").GetString(), Is.EqualTo("user@example.invalid"));
                }
                return ApiTestHttp.Json(HttpStatusCode.OK, """{"status":"OK"}""");
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            await client.MigrateAuthToSamlAsync("ldap", matches, auto);
        }
    }
}
