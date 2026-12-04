using Mattermost.Exceptions;
using Mattermost.Models.Enums;
using Mattermost.Models.Teams;
using System.Net;
using System.Text.Json;

namespace Mattermost.Tests
{
    internal class AccountLifecycleTests
    {
        [TestCase(true, "/users/password/reset")]
        [TestCase(false, "/users/email/verify")]
        public async Task UsesUnchangedOneTimeTokenWithoutAuthorizationAsync(bool reset, string path)
        {
            const string oneTimeToken = "email-token-fixture";
            const string newPassword = " Password with spaces! ";
            using HttpClient http = new HttpClient(new DelegateHttpMessageHandler(async (request, cancellationToken) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Post));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo("/chat/api/v4" + path));
                Assert.That(request.Headers.Authorization, Is.Null);
                using JsonDocument body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(cancellationToken));
                Assert.That(body.RootElement.GetProperty("token").GetString(), Is.EqualTo(oneTimeToken));
                Assert.That(body.RootElement.EnumerateObject().Count(), Is.EqualTo(reset ? 2 : 1));
                if (reset)
                {
                    Assert.That(body.RootElement.GetProperty("new_password").GetString(), Is.EqualTo(newPassword));
                }
                return ApiTestHttp.Json(HttpStatusCode.OK, """{"status":"OK"}""");
            }));
            using MattermostClient client = ApiTestHttp.Client(http);
            if (reset)
            {
                await client.ResetPasswordAsync(oneTimeToken, newPassword);
            }
            else
            {
                await client.VerifyUserEmailWithTokenAsync(oneTimeToken);
            }
        }

        [TestCase(true, "promote")]
        [TestCase(false, "demote")]
        public async Task ChangesGuestRoleThroughNativePostAsync(bool promote, string operation)
        {
            using HttpClient http = ApiTestHttp.Create((request, _) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Post));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo("/chat/api/v4/users/user%2F1/" + operation));
                Assert.That(request.Content, Is.Null);
                return Task.FromResult(ApiTestHttp.Json(HttpStatusCode.OK, """{"status":"OK"}"""));
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            if (promote)
            {
                await client.PromoteGuestToUserAsync(" user/1 ");
            }
            else
            {
                await client.DemoteUserToGuestAsync(" user/1 ");
            }
        }

        [Test]
        public async Task DeletesRecentStatusWithMatchingBodyAsync()
        {
            DateTimeOffset expiresAt = new DateTimeOffset(2000, 5, 1, 10, 1, 0, TimeSpan.FromHours(2));
            using HttpClient http = ApiTestHttp.Create(async (request, token) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Delete));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo("/chat/api/v4/users/user%2F1/status/custom/recent"));
                using JsonDocument body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));
                Assert.That(body.RootElement.GetProperty("emoji").GetString(), Is.EqualTo("hourglass"));
                Assert.That(body.RootElement.GetProperty("text").GetString(), Is.EqualTo(" Exact status "));
                Assert.That(body.RootElement.GetProperty("duration").GetString(), Is.EqualTo("date_and_time"));
                Assert.That(body.RootElement.GetProperty("expires_at").GetDateTimeOffset(), Is.EqualTo(expiresAt));
                return ApiTestHttp.Json(HttpStatusCode.OK, """{"status":"OK"}""");
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            await client.RemoveRecentUserCustomStatusAsync(" user/1 ", "hourglass", " Exact status ",
                CustomStatusDuration.DateAndTime, expiresAt);
        }

        [TestCase(false, false, "")]
        [TestCase(true, true, "?graceful=true&guest_magic_link=true")]
        public async Task InvitesGuestsWithNativeBodyAndResponseAsync(bool graceful, bool guestMagicLink, string query)
        {
            using HttpClient http = ApiTestHttp.Create(async (request, token) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Post));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo("/chat/api/v4/teams/team%2F1/invite-guests/email" + query));
                using JsonDocument body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));
                Assert.That(body.RootElement.GetProperty("emails")[0].GetString(), Is.EqualTo("guest@example.invalid"));
                Assert.That(body.RootElement.GetProperty("channels")[0].GetString(), Is.EqualTo("channel-1"));
                Assert.That(body.RootElement.TryGetProperty("message", out JsonElement message), Is.EqualTo(graceful));
                if (graceful)
                {
                    Assert.That(message.GetString(), Is.EqualTo("Welcome"));
                    return ApiTestHttp.Json(HttpStatusCode.OK,
                        """[{"email":"guest@example.invalid","error":null},{"email":"bad@example.invalid","error":{"id":"invite.rejected","status_code":400}}]""");
                }
                return ApiTestHttp.Json(HttpStatusCode.OK, """{"status":"OK"}""");
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            string[] emails = [" guest@example.invalid "];
            string[] channels = [" channel-1 "];
            if (graceful)
            {
                IReadOnlyList<EmailInvitationResult> results = await client.InviteGuestsToTeamWithResultsAsync(" team/1 ", emails,
                    channels, " Welcome ", guestMagicLink);
                Assert.That(results, Has.Count.EqualTo(2));
                Assert.That(results[0].Email, Is.EqualTo("guest@example.invalid"));
                Assert.That(results[0].Error, Is.Null);
                Assert.That(results[1].Error!.Id, Is.EqualTo("invite.rejected"));
                Assert.That(results[1].Error!.StatusCode, Is.EqualTo(400));
            }
            else
            {
                await client.InviteGuestsToTeamAsync(" team/1 ", emails, channels);
            }
        }

        [TestCase(HttpStatusCode.OK)]
        [TestCase(HttpStatusCode.Forbidden)]
        public async Task InvalidatesPendingInvitationsWithoutBodyAsync(HttpStatusCode status)
        {
            const string path = "/chat/api/v4/teams/invites/email";
            using HttpClient http = ApiTestHttp.Create((request, _) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Delete));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo(path));
                Assert.That(request.Content, Is.Null);
                return Task.FromResult(ApiTestHttp.Json(status, """{"status":"fixture"}"""));
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            if (status == HttpStatusCode.OK)
            {
                await client.InvalidateEmailInvitationsAsync();
            }
            else
            {
                MattermostClientException? error = await Assert.ThrowsAsync<MattermostClientException>(
                    () => client.InvalidateEmailInvitationsAsync());
                Assert.That(error!.StatusCode, Is.EqualTo(status));
            }
        }
    }
}
