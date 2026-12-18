using Mattermost.Exceptions;
using Mattermost.Models.Users;
using System.Net;
using System.Net.WebSockets;
using System.Text.Json;

namespace Mattermost.Tests
{
    internal class ProviderLoginTests
    {
        [Test]
        public async Task DelayedLogout_DoesNotClearANewerLogin()
        {
            var releaseLogout = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            using HttpClient http = new HttpClient(new DelegateHttpMessageHandler(async (request, token) =>
            {
                string path = request.RequestUri!.AbsolutePath;
                if (path.EndsWith("/logout", StringComparison.Ordinal))
                {
                    Assert.That(request.Headers.Authorization!.Parameter, Is.EqualTo("first-session"));
                    await releaseLogout.Task.WaitAsync(token);
                    return ApiTestHttp.Json(HttpStatusCode.OK, "{}");
                }
                string id = path.EndsWith("/desktop_token", StringComparison.Ordinal) ? "second" : "first";
                HttpResponseMessage response = ApiTestHttp.Json(HttpStatusCode.OK, JsonSerializer.Serialize(new { id }));
                response.Headers.Add("Token", id + "-session");
                return response;
            }));
            using WebSocketTestServer server = new WebSocketTestServer();
            using MattermostClient client = new MattermostClient(server.Address, http);
            await client.LoginAsync("first", "fixture password");
            Task logout = client.LogoutAsync();
            await client.LoginWithDesktopTokenAsync("test");

            await AssertReceiverSurvivesLogoutAsync(client, server, releaseLogout, logout, "second");
        }

        [Test]
        public async Task DelayedLogout_DoesNotClearANewSessionWithTheSameApiKey()
        {
            var releaseLogout = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            int logouts = 0;
            using HttpClient http = ApiTestHttp.Create(async (request, token) =>
            {
                Assert.That(request.RequestUri!.AbsolutePath, Is.EqualTo("/chat/api/v4/users/logout"));
                if (Interlocked.Increment(ref logouts) == 1)
                {
                    await releaseLogout.Task.WaitAsync(token);
                }
                return ApiTestHttp.Json(HttpStatusCode.OK, "{}");
            });
            using WebSocketTestServer server = new WebSocketTestServer();
            using MattermostClient client = new MattermostClient(server.Address + "/chat", "test-token", http);
            Task delayedLogout = client.LogoutAsync();
            await client.LogoutAsync().WaitAsync(TimeSpan.FromSeconds(5));
            Assert.Throws<AuthorizationException>(() => _ = client.CurrentUserInfo);

            await AssertReceiverSurvivesLogoutAsync(client, server, releaseLogout, delayedLogout, "user-1");
        }

        private static async Task AssertReceiverSurvivesLogoutAsync(MattermostClient client, WebSocketTestServer server,
            TaskCompletionSource releaseLogout, Task logout, string expectedUserId)
        {
            using CancellationTokenSource timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            var connected = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            client.OnConnected += (_, _) => connected.TrySetResult();
            await client.StartReceivingAsync(timeout.Token);
            using WebSocket peer = await server.AcceptAsync(timeout.Token);
            int seq = await WebSocketTestServer.ReadChallengeAsync(peer, timeout.Token);
            await WebSocketTestServer.SendAsync(peer, new { seq_reply = seq, status = "OK" }, timeout.Token);
            await connected.Task.WaitAsync(timeout.Token);
            releaseLogout.SetResult();
            await logout.WaitAsync(timeout.Token);

            Assert.That(client.IsConnected, Is.True);
            Assert.That(client.CurrentUserInfo.Id, Is.EqualTo(expectedUserId));
            await WebSocketTestServer.StopAsync(client, peer, timeout.Token);
        }

        [TestCase("{")]
        [TestCase("{}")]
        [TestCase("null")]
        public async Task InvalidPasswordLoginResponse_PreservesBothIdentityAndToken(string invalidUser)
        {
            int attempts = 0;
            using HttpClient http = new HttpClient(new DelegateHttpMessageHandler((request, _) =>
            {
                if (request.Method == HttpMethod.Get)
                {
                    Assert.That(request.Headers.Authorization!.Parameter, Is.EqualTo("original-session"));
                    return Task.FromResult(ApiTestHttp.Json(HttpStatusCode.OK, """{"id":"original"}"""));
                }
                bool first = ++attempts == 1;
                HttpResponseMessage response = ApiTestHttp.Json(HttpStatusCode.OK, first ? """{"id":"original"}""" : invalidUser);
                response.Headers.Add("Token", first ? "original-session" : "replacement-session");
                return Task.FromResult(response);
            }));
            using MattermostClient client = new MattermostClient("https://mattermost.example", http);
            User original = await client.LoginAsync("first", "fixture password");
            original.Id = "changed-by-caller";

            await Assert.ThrowsAsync<JsonException>(() => client.LoginAsync("second", "fixture password"));

            Assert.That(client.CurrentUserInfo.Id, Is.EqualTo("original"));
            Assert.That((await client.GetMeAsync()).Id, Is.EqualTo("original"));
        }

        [Test]
        public async Task GetMe_RejectsAProfileFromAnotherSession()
        {
            using HttpClient http = new HttpClient(new DelegateHttpMessageHandler((request, _) =>
            {
                if (request.Method == HttpMethod.Get)
                {
                    return Task.FromResult(ApiTestHttp.Json(HttpStatusCode.OK, """{"id":"second"}"""));
                }
                HttpResponseMessage response = ApiTestHttp.Json(HttpStatusCode.OK, """{"id":"first"}""");
                response.Headers.Add("Token", "first-session");
                return Task.FromResult(response);
            }));
            using MattermostClient client = new MattermostClient("https://mattermost.example", http);
            await client.LoginAsync("first", "fixture password");

            await Assert.ThrowsAsync<AuthorizationException>(() => client.GetMeAsync());

            Assert.That(client.CurrentUserInfo.Id, Is.EqualTo("first"));
        }

        [Test]
        public async Task ConcurrentProfileReadsKeepNewestServerVersion([Values] bool newerFirst)
        {
            using CancellationTokenSource timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            var first = new TaskCompletionSource<HttpResponseMessage>(TaskCreationOptions.RunContinuationsAsynchronously);
            var second = new TaskCompletionSource<HttpResponseMessage>(TaskCreationOptions.RunContinuationsAsynchronously);
            int reads = 0;
            using HttpClient http = new HttpClient(new DelegateHttpMessageHandler((request, token) =>
            {
                if (request.Method == HttpMethod.Get)
                {
                    return (++reads == 1 ? first.Task : second.Task).WaitAsync(token);
                }
                HttpResponseMessage login = ApiTestHttp.Json(HttpStatusCode.OK, """{"id":"me","update_at":1}""");
                login.Headers.Add("Token", "session");
                return Task.FromResult(login);
            }));
            using MattermostClient client = new MattermostClient("https://mattermost.example", http);
            await client.LoginAsync("me", "fixture password");
            Task<User> older = client.GetMeAsync();
            Task<User> newer = client.GetMeAsync();
            HttpResponseMessage oldProfile = ApiTestHttp.Json(HttpStatusCode.OK, """{"id":"me","username":"old","update_at":2}""");
            HttpResponseMessage newProfile = ApiTestHttp.Json(HttpStatusCode.OK, """{"id":"me","username":"new","update_at":3}""");
            if (newerFirst)
            {
                second.SetResult(newProfile);
                await newer.WaitAsync(timeout.Token);
                first.SetResult(oldProfile);
            }
            else
            {
                first.SetResult(oldProfile);
                await older.WaitAsync(timeout.Token);
                second.SetResult(newProfile);
            }
            Assert.That((await older.WaitAsync(timeout.Token)).Username, Is.EqualTo("old"));
            User latest = await newer.WaitAsync(timeout.Token);
            latest.Username = "changed by caller";
            Assert.That(client.CurrentUserInfo.Username, Is.EqualTo("new"));
            Assert.That(client.CurrentUserInfo.UpdatedAtUnixTimestamp, Is.EqualTo(3));
        }

        [Test]
        public async Task CancelledOrRejectedLoginDoesNotBlockRetry()
        {
            using CancellationTokenSource cancellation = new CancellationTokenSource();
            var pending = new TaskCompletionSource<HttpResponseMessage>(TaskCreationOptions.RunContinuationsAsynchronously);
            int requests = 0;
            using HttpClient http = new HttpClient(new DelegateHttpMessageHandler((_, token) =>
            {
                if (++requests == 1)
                {
                    return pending.Task.WaitAsync(token);
                }
                if (requests == 2)
                {
                    return Task.FromResult(ApiTestHttp.Json(HttpStatusCode.Unauthorized, "{}"));
                }
                HttpResponseMessage response = ApiTestHttp.Json(HttpStatusCode.OK, """{"id":"success"}""");
                response.Headers.Add("Token", "new-session");
                return Task.FromResult(response);
            }));
            using MattermostClient client = new MattermostClient("https://mattermost.example", http);
            Task login = client.LoginWithDesktopTokenAsync("test", cancellationToken: cancellation.Token);
            await cancellation.CancelAsync();
            await Assert.CatchAsync<OperationCanceledException>(() => login.WaitAsync(TimeSpan.FromSeconds(5)));
            await Assert.ThrowsAsync<AuthorizationException>(() => client.LoginAsync("user", "rejected"));
            User user = await client.LoginAsync("user", "fixture password");
            Assert.That(user.Id, Is.EqualTo("success"));
        }

        [Test]
        public async Task DelayedProfileResponse_DoesNotOverwriteANewerLogin()
        {
            var requested = new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);
            var responseReady = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            int attempts = 0;
            using HttpClient http = new HttpClient(new DelegateHttpMessageHandler(async (request, token) =>
            {
                if (request.Method == HttpMethod.Get)
                {
                    if (requested.TrySetResult(request.Headers.Authorization?.Parameter))
                    {
                        await responseReady.Task.WaitAsync(token);
                        return ApiTestHttp.Json(HttpStatusCode.OK, """{"id":"original"}""");
                    }
                    Assert.That(request.Headers.Authorization!.Parameter, Is.EqualTo("replacement-session"));
                    return ApiTestHttp.Json(HttpStatusCode.OK, """{"id":"replacement"}""");
                }
                string id = ++attempts == 1 ? "original" : "replacement";
                HttpResponseMessage response = ApiTestHttp.Json(HttpStatusCode.OK, JsonSerializer.Serialize(new { id }));
                response.Headers.Add("Token", id + "-session");
                return response;
            }));
            using MattermostClient client = new MattermostClient("https://mattermost.example", http);
            await client.LoginAsync("original", "fixture password");
            Task<User> profile = client.GetMeAsync();
            Assert.That(await requested.Task.WaitAsync(TimeSpan.FromSeconds(5)), Is.EqualTo("original-session"));
            await client.LoginWithDesktopTokenAsync("replacement");
            Assert.That((await client.GetMeAsync()).Id, Is.EqualTo("replacement"));
            responseReady.SetResult();

            Assert.That((await profile).Id, Is.EqualTo("original"));
            Assert.That(client.CurrentUserInfo.Id, Is.EqualTo("replacement"));
        }

        [TestCase(false, "/api/v4/users/login/desktop_token", "token")]
        [TestCase(true, "/oauth/intune", "access_token")]
        public async Task StoresOnlyTheNewServerIssuedSessionAsync(bool intune, string path, string tokenField)
        {
            using HttpClient http = new HttpClient(new DelegateHttpMessageHandler(async (request, cancellationToken) =>
            {
                if (request.RequestUri!.AbsolutePath.EndsWith("/users/me", StringComparison.Ordinal))
                {
                    Assert.That(request.Headers.Authorization!.Parameter, Is.EqualTo("issued-session-fixture"));
                    return ApiTestHttp.Json(HttpStatusCode.OK, """{"id":"fixture-user"}""");
                }
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Post));
                Assert.That(request.RequestUri.AbsolutePath, Is.EqualTo("/chat" + path));
                Assert.That(request.Headers.Authorization, Is.Null);
                using JsonDocument body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(cancellationToken));
                Assert.That(body.RootElement.GetProperty(tokenField).GetString(), Is.EqualTo("provider-token-fixture"));
                Assert.That(body.RootElement.GetProperty("device_id").GetString(), Is.EqualTo("device-fixture"));
                Assert.That(body.RootElement.TryGetProperty("voip_device_id", out JsonElement voip), Is.EqualTo(intune));
                if (intune)
                {
                    Assert.That(voip.GetString(), Is.EqualTo("voip-fixture"));
                }
                HttpResponseMessage response = ApiTestHttp.Json(HttpStatusCode.OK, """{"id":"fixture-user"}""");
                response.Headers.Add("Token", "issued-session-fixture");
                return response;
            }));
            using MattermostClient client = new MattermostClient("https://mattermost.example/chat", http);
            User user = intune
                ? await client.LoginWithIntuneAsync("provider-token-fixture", "device-fixture", "voip-fixture")
                : await client.LoginWithDesktopTokenAsync("provider-token-fixture", "device-fixture");
            Assert.That(user.Id, Is.EqualTo("fixture-user"));
            Assert.That(client.CurrentUserInfo.Id, Is.EqualTo(user.Id));
            Assert.That(await client.GetMeAsync(), Is.Not.Null);
        }

        [Test]
        public async Task SsoExchangeDoesNotReplaceAnExistingSessionAsync()
        {
            using HttpClient http = new HttpClient(new DelegateHttpMessageHandler(async (request, token) =>
            {
                if (request.RequestUri!.AbsolutePath.EndsWith("/users/me", StringComparison.Ordinal))
                {
                    Assert.That(request.Headers.Authorization!.Parameter, Is.EqualTo("test-token"));
                    return ApiTestHttp.Json(HttpStatusCode.OK, """{"id":"existing-user"}""");
                }
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Post));
                Assert.That(request.RequestUri.PathAndQuery, Is.EqualTo("/chat/api/v4/users/login/sso/code-exchange"));
                Assert.That(request.Headers.Authorization, Is.Null);
                using JsonDocument body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));
                Assert.That(body.RootElement.GetProperty("login_code").GetString(), Is.EqualTo("login-code"));
                Assert.That(body.RootElement.GetProperty("code_verifier").GetString(), Is.EqualTo("original-verifier"));
                Assert.That(body.RootElement.GetProperty("state").GetString(), Is.EqualTo("original-state"));
                return ApiTestHttp.Json(HttpStatusCode.OK, """{"token":"new-session-fixture","csrf":"csrf-fixture"}""");
            }));
            using MattermostClient client = ApiTestHttp.Client(http);
            Assert.That((await client.GetMeAsync()).Id, Is.EqualTo("existing-user"));
            SsoSessionTokens result = await client.ExchangeSsoLoginCodeAsync("login-code", "original-verifier", "original-state");
            Assert.That(result.Token, Is.EqualTo("new-session-fixture"));
            Assert.That(result.CsrfToken, Is.EqualTo("csrf-fixture"));
            Assert.That((await client.GetMeAsync()).Id, Is.EqualTo("existing-user"));
        }

        [Test]
        public async Task LoginTypeReadsGuestFieldsWithoutSendingBearerAsync()
        {
            using HttpClient http = new HttpClient(new DelegateHttpMessageHandler(async (request, token) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Post));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo("/chat/api/v4/users/login/type"));
                Assert.That(request.Headers.Authorization, Is.Null);
                using JsonDocument body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));
                Assert.That(body.RootElement.GetProperty("id").GetString(), Is.EqualTo("fixture-user"));
                Assert.That(body.RootElement.GetProperty("login_id").GetString(), Is.EqualTo("login"));
                Assert.That(body.RootElement.GetProperty("device_id").GetString(), Is.EqualTo("device"));
                return ApiTestHttp.Json(HttpStatusCode.OK, """{"auth_service":"","is_deactivated":true}""");
            }));
            using MattermostClient client = ApiTestHttp.Client(http);
            LoginAuthenticationType result = await client.GetLoginTypeAsync(" login ", "fixture-user", "device");
            Assert.That(result.AuthService, Is.Empty);
            Assert.That(result.IsDeactivated, Is.True);
        }

        [TestCase("email", "ldap", false)]
        [TestCase("saml", "email", true)]
        public async Task SwitchSendsSessionOnlyWhenRequiredAndDoesNotFollowLinkAsync(string from, string to, bool requiresSession)
        {
            using HttpClient http = new HttpClient(new DelegateHttpMessageHandler(async (request, token) =>
            {
                if (request.RequestUri!.AbsolutePath.EndsWith("/users/me", StringComparison.Ordinal))
                {
                    Assert.That(requiresSession, Is.True);
                    return ApiTestHttp.Json(HttpStatusCode.OK, """{"id":"fixture-user"}""");
                }
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Post));
                Assert.That(request.RequestUri.PathAndQuery, Is.EqualTo("/chat/api/v4/users/login/switch"));
                Assert.That(request.Headers.Authorization?.Parameter, Is.EqualTo(requiresSession ? "test-token" : null));
                using JsonDocument body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));
                Assert.That(body.RootElement.GetProperty("current_service").GetString(), Is.EqualTo(from));
                Assert.That(body.RootElement.GetProperty("new_service").GetString(), Is.EqualTo(to));
                Assert.That(body.RootElement.GetProperty("password").GetString(), Is.EqualTo(" fixture password "));
                Assert.That(body.RootElement.GetProperty("new_password").GetString(), Is.EqualTo(" new fixture password "));
                Assert.That(body.RootElement.GetProperty("ldap_id").GetString(), Is.EqualTo("ldap-user"));
                return ApiTestHttp.Json(HttpStatusCode.OK, """{"follow_link":"https://identity.example.invalid/complete"}""");
            }));
            using MattermostClient client = ApiTestHttp.Client(http);
            string link = await client.SwitchLoginMethodAsync(new LoginMethodSwitch
            {
                CurrentService = from, NewService = to, Password = " fixture password ", NewPassword = " new fixture password ", LdapId = "ldap-user"
            });
            Assert.That(link, Is.EqualTo("https://identity.example.invalid/complete"));
        }

        [Test]
        public async Task FailedLoginDoesNotDiscardCurrentSessionAsync()
        {
            using HttpClient http = new HttpClient(new DelegateHttpMessageHandler((request, _) =>
            {
                if (request.RequestUri!.AbsolutePath.EndsWith("/users/me", StringComparison.Ordinal))
                {
                    Assert.That(request.Headers.Authorization!.Parameter, Is.EqualTo("original-session"));
                    return Task.FromResult(ApiTestHttp.Json(HttpStatusCode.OK, """{"id":"original-user"}"""));
                }
                HttpResponseMessage response = ApiTestHttp.Json(HttpStatusCode.OK, """{"id":"original-user"}""");
                if (request.RequestUri.AbsolutePath.EndsWith("/users/login", StringComparison.Ordinal))
                {
                    response.Headers.Add("Token", "original-session");
                }
                return Task.FromResult(response);
            }));
            using MattermostClient client = new MattermostClient("https://mattermost.example/chat", http);
            await client.LoginAsync("original", "fixture password");
            await Assert.ThrowsAsync<AuthorizationException>(() => client.LoginWithDesktopTokenAsync("no-issued-session"));
            Assert.That((await client.GetMeAsync()).Id, Is.EqualTo("original-user"));
        }
    }
}
