using Mattermost.Exceptions;
using Mattermost.Models.Federation;
using Mattermost.Models.Users;
using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;

namespace Mattermost.Tests
{
    [TestFixture]
    internal class AuthenticationTransportTests
    {
        private const string UserJson = "{\"id\":\"transport-user\",\"username\":\"transport\"}";
        private static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(10);

        [Test]
        public async Task ExternalTransport_UsesSendAsyncOverrideForLoginProfileAndLogout()
        {
            using RecordingHttpClient http = new RecordingHttpClient(new DelegateHttpMessageHandler((request, _) =>
            {
                HttpResponseMessage response = ApiTestHttp.Json(HttpStatusCode.OK, UserJson);
                if (request.RequestUri!.AbsolutePath == "/api/v4/users/login")
                {
                    response.Headers.Add("Token", "login-token");
                }
                return Task.FromResult(response);
            }));
            using MattermostClient client = new MattermostClient("https://mattermost.example", http);

            await client.LoginAsync("transport", "test-password");
            await client.GetMeAsync();
            await client.LogoutAsync();

            Assert.That(http.Paths, Is.EqualTo(new[] { "/api/v4/users/login", "/api/v4/users/me", "/api/v4/users/logout" }));
        }

        [Test]
        public async Task ApiToken_IgnoresResponseCookiesAndRetainsBearerAuthentication([Values(false, true)] bool uriConstructor)
        {
            using TcpListener listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            string server = GetServerUrl(listener);
            using CancellationTokenSource timeout = new CancellationTokenSource(RequestTimeout);
            Task<IList<string>> received = ReceiveAsync(listener, timeout.Token,
                Response(UserJson, "Set-Cookie: MMAUTHTOKEN=cookie-session; Path=/\r\n"), Response(UserJson), Response("{}"));
            using MattermostClient client = uriConstructor
                ? new MattermostClient(new Uri(server), "api-token")
                : new MattermostClient(server, "api-token");

            User user = await client.GetMeAsync().WaitAsync(timeout.Token);
            Assert.That(user.Id, Is.EqualTo("transport-user"));
            await client.LogoutAsync().WaitAsync(timeout.Token);
            IList<string> requests = await received;

            Assert.That(requests[0], Does.StartWith("GET /api/v4/users/me HTTP/1.1\r\n"));
            Assert.That(requests[1], Does.StartWith("GET /api/v4/users/me HTTP/1.1\r\n"));
            Assert.That(requests[2], Does.StartWith("POST /api/v4/users/logout HTTP/1.1\r\n"));
            Assert.That(requests.All(request => request.Contains("\r\nAuthorization: Bearer api-token\r\n", StringComparison.Ordinal)), Is.True);
            Assert.That(requests.All(request => !request.Contains("\r\nCookie:", StringComparison.OrdinalIgnoreCase)), Is.True);
        }

        [Test]
        public async Task PasswordLogin_UsesTokenHeaderWithoutCookiesAndLogoutClearsSession([Values(false, true)] bool uriConstructor)
        {
            using TcpListener listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            string server = GetServerUrl(listener);
            using CancellationTokenSource timeout = new CancellationTokenSource(RequestTimeout);
            Task<IList<string>> received = ReceiveAsync(listener, timeout.Token,
                Response(UserJson, "Token: login-token\r\nSet-Cookie: MMAUTHTOKEN=cookie-session; Path=/\r\n"),
                Response(UserJson), Response("{}"));
            using MattermostClient client = uriConstructor ? new MattermostClient(new Uri(server)) : new MattermostClient(server);

            User loggedIn = await client.LoginAsync("transport", "test-password").WaitAsync(timeout.Token);
            Assert.That(loggedIn.Id, Is.EqualTo("transport-user"));
            Assert.That((await client.GetMeAsync().WaitAsync(timeout.Token)).Id, Is.EqualTo(loggedIn.Id));
            await client.LogoutAsync().WaitAsync(timeout.Token);
            await Assert.ThrowsAsync<AuthorizationException>(() => client.GetMeAsync());
            IList<string> requests = await received;

            Assert.That(requests[0], Does.StartWith("POST /api/v4/users/login HTTP/1.1\r\n"));
            Assert.That(requests[0], Does.Not.Contain("\r\nAuthorization:"));
            using JsonDocument login = JsonDocument.Parse(requests[0].Split("\r\n\r\n", 2)[1]);
            Assert.That(login.RootElement.GetProperty("login_id").GetString(), Is.EqualTo("transport"));
            Assert.That(login.RootElement.GetProperty("password").GetString(), Is.EqualTo("test-password"));
            Assert.That(requests.Skip(1).All(request => request.Contains("\r\nAuthorization: Bearer login-token\r\n", StringComparison.Ordinal)), Is.True);
            Assert.That(requests.All(request => !request.Contains("\r\nCookie:", StringComparison.OrdinalIgnoreCase)), Is.True);
        }

        [Test]
        public async Task ExternalTransport_PreservesCookieSettingsHeadersAndOwnership([Values(false, true)] bool useCookies,
            [Values(false, true)] bool uriConstructor)
        {
            using TcpListener listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            string server = GetServerUrl(listener);
            using CancellationTokenSource timeout = new CancellationTokenSource(RequestTimeout);
            Task<IList<string>> received = ReceiveAsync(listener, timeout.Token, Response(UserJson), Response(UserJson), Response("{}"));
            CookieContainer cookies = new CookieContainer();
            cookies.Add(new Uri(server), new Cookie("MMAUTHTOKEN", "external-session", "/"));
            using HttpClientHandler handler = new HttpClientHandler { UseCookies = useCookies, CookieContainer = cookies };
            using HttpClient http = new HttpClient(handler) { Timeout = RequestTimeout, BaseAddress = new Uri(server + "/external/") };
            http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", "ZXh0ZXJuYWw=");
            using MattermostClient client = uriConstructor
                ? new MattermostClient(new Uri(server), "api-token", http)
                : new MattermostClient(server, "api-token", http);

            await client.GetMeAsync().WaitAsync(timeout.Token);
            client.Dispose();
            using HttpResponseMessage response = await http.GetAsync(server + "/probe", timeout.Token);
            IList<string> requests = await received;

            Assert.That(handler.UseCookies, Is.EqualTo(useCookies));
            Assert.That(handler.CookieContainer, Is.SameAs(cookies));
            Assert.That(cookies.GetCookies(new Uri(server))["MMAUTHTOKEN"]!.Value, Is.EqualTo("external-session"));
            Assert.That(http.Timeout, Is.EqualTo(RequestTimeout));
            Assert.That(http.BaseAddress, Is.EqualTo(new Uri(server + "/external/")));
            Assert.That(http.DefaultRequestHeaders.Authorization!.Scheme, Is.EqualTo("Basic"));
            Assert.That(requests.Take(2).All(request => request.Contains("\r\nAuthorization: Bearer api-token\r\n", StringComparison.Ordinal)), Is.True);
            Assert.That(requests.All(request => request.Contains("\r\nCookie: MMAUTHTOKEN=external-session\r\n", StringComparison.Ordinal) == useCookies), Is.True);
            Assert.That(requests[2], Does.Contain("\r\nAuthorization: Basic ZXh0ZXJuYWw=\r\n"));
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        }

        [Test]
        public async Task OwnedTransport_RetainsTimeoutAndIsDisposedWithClient()
        {
            using MattermostClient client = new MattermostClient("https://mattermost.example");
            HttpClient http = client.HttpClient;
            Assert.That(http.Timeout, Is.EqualTo(TimeSpan.FromSeconds(60)));
            client.Dispose();
            await Assert.ThrowsAsync<ObjectDisposedException>(() => http.GetAsync("https://mattermost.example"));
        }

        [Test]
        public async Task ManualTestReturnsRedirectWithoutFollowingItOrRetainingItsCookie()
        {
            using TcpListener listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            string server = GetServerUrl(listener);
            using CancellationTokenSource timeout = new CancellationTokenSource(RequestTimeout);
            const string response = "HTTP/1.1 307 Temporary Redirect\r\nConnection: close\r\nContent-Length: 0\r\n" +
                "Location: /channels/town-square\r\nSet-Cookie: MMAUTHTOKEN=manual-fixture; Path=/\r\n\r\n";
            Task<IList<string>> received = ReceiveAsync(listener, timeout.Token, response, Response(UserJson), Response(UserJson));
            using MattermostClient client = new MattermostClient(server + "/chat", "api-token");

            Uri? location = await client.RunManualTestAsync(" general ", "id&value", "fixture-name", "Team #1", timeout.Token);
            Assert.That(location?.OriginalString, Is.EqualTo("/channels/town-square"));
            await client.GetMeAsync().WaitAsync(timeout.Token);
            IList<string> requests = await received;
            Assert.That(requests[0], Does.StartWith(
                "GET /chat/manualtest?test=general&uid=id%26value&username=fixture-name&teamname=Team%20%231 HTTP/1.1\r\n"));
            Assert.That(requests[0], Does.Not.Contain("\r\nAuthorization:"));
            Assert.That(requests.Skip(1).All(request => request.StartsWith("GET /chat/api/v4/users/me HTTP/1.1\r\n", StringComparison.Ordinal)), Is.True);
            Assert.That(requests.Skip(1).All(request => request.Contains("\r\nAuthorization: Bearer api-token\r\n", StringComparison.Ordinal)), Is.True);
            Assert.That(requests.All(request => !request.Contains("\r\nCookie:", StringComparison.OrdinalIgnoreCase)), Is.True);
        }

        [TestCase(false)]
        [TestCase(true)]
        public async Task CwsLoginRequiresTokenAndNeverFollowsBrowserRedirect(bool issuedToken)
        {
            using TcpListener listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            string server = GetServerUrl(listener);
            using CancellationTokenSource timeout = new CancellationTokenSource(RequestTimeout);
            string response = "HTTP/1.1 302 Found\r\nConnection: close\r\nContent-Length: 0\r\n" +
                "Location: /boards\r\nSet-Cookie: MMAUTHTOKEN=browser-fixture; Path=/\r\n" +
                (issuedToken ? "Token: cloud-session-fixture\r\n" : string.Empty) + "\r\n";
            Task<IList<string>> received = ReceiveAsync(listener, timeout.Token,
                issuedToken ? [response, Response(UserJson)] : [response]);
            using MattermostClient client = new MattermostClient(server + "/chat");

            if (issuedToken)
            {
                CwsLoginResult login = await client.LoginWithCwsTokenAsync("person@example.invalid", "fixture+cws",
                    "focalboard", cancellationToken: timeout.Token);
                Assert.That(login.User.Id, Is.EqualTo("transport-user"));
                Assert.That(login.RedirectLocation?.OriginalString, Is.EqualTo("/boards"));
                Assert.That(client.CurrentUserInfo.Id, Is.EqualTo(login.User.Id));
            }
            else
            {
                await Assert.ThrowsAsync<AuthorizationException>(() => client.LoginWithCwsTokenAsync("person@example.invalid",
                    "fixture+cws", "focalboard", cancellationToken: timeout.Token));
            }
            IList<string> requests = await received;
            Assert.That(requests[0], Does.StartWith("POST /chat/api/v4/users/login/cws HTTP/1.1\r\n"));
            Assert.That(requests[0], Does.Contain("application/x-www-form-urlencoded"));
            Assert.That(requests[0], Does.EndWith("login_id=person%40example.invalid&cws_token=fixture%2Bcws&utm_campaign=focalboard"));
            Assert.That(requests[0], Does.Not.Contain("\r\nAuthorization:"));
            Assert.That(requests.All(request => !request.Contains("\r\nCookie:", StringComparison.OrdinalIgnoreCase)), Is.True);
            if (issuedToken)
            {
                Assert.That(requests[1], Does.StartWith("GET /chat/api/v4/users/me HTTP/1.1\r\n"));
                Assert.That(requests[1], Does.Contain("\r\nAuthorization: Bearer cloud-session-fixture\r\n"));
            }
        }

        [Test]
        public async Task CwsWebhookSendsOnlyCloudCredentialAndDoesNotFollowRedirect()
        {
            using TcpListener listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            using CancellationTokenSource timeout = new CancellationTokenSource(RequestTimeout);
            const string response = "HTTP/1.1 307 Temporary Redirect\r\nConnection: close\r\nContent-Length: 0\r\n" +
                "Location: /redirected\r\n\r\n";
            Task<IList<string>> received = ReceiveAsync(listener, timeout.Token, response);
            using MattermostClient client = new MattermostClient(GetServerUrl(listener) + "/chat", "user-api-fixture");
            using JsonDocument payload = JsonDocument.Parse("""{"event":"test-fixture"}""");
            MattermostClientException? error = await Assert.ThrowsAsync<MattermostClientException>(
                () => client.PostCwsWebhookAsync("cloud-header-fixture", payload.RootElement, timeout.Token));
            Assert.That(error!.StatusCode, Is.EqualTo(HttpStatusCode.TemporaryRedirect));
            string request = (await received).Single();
            Assert.That(request, Does.StartWith("POST /chat/api/v4/cloud/webhook HTTP/1.1\r\n"));
            Assert.That(request, Does.Contain("\r\nX-Cloud-Token: cloud-header-fixture\r\n"));
            Assert.That(request, Does.Not.Contain("\r\nAuthorization:"));
            Assert.That(request, Does.Not.Contain("\r\nCookie:"));
            Assert.That(request, Does.EndWith("""{"event":"test-fixture"}"""));
        }

        [Test]
        public async Task RestrictedRequestsUseTheConfiguredProxyWithoutRedirectsOrCookies()
        {
            using TcpListener listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            using CancellationTokenSource timeout = new CancellationTokenSource(RequestTimeout);
            const string redirect = "HTTP/1.1 307 Temporary Redirect\r\nConnection: close\r\nContent-Length: 0\r\n" +
                "Location: /unexpected\r\nSet-Cookie: MMAUTHTOKEN=redirect-fixture; Path=/\r\n\r\n";
            const string cws = "HTTP/1.1 302 Found\r\nConnection: close\r\nContent-Length: 0\r\nLocation: /boards\r\n" +
                "Token: cws-session-fixture\r\nSet-Cookie: MMAUTHTOKEN=login-fixture; Path=/\r\n\r\n";
            Task<IList<string>> received = ReceiveAsync(listener, timeout.Token, cws, Response(UserJson), redirect, redirect,
                Response("{\"sent_at\":1,\"recv_at\":2}"));
            int ordinaryCalls = 0;
            using HttpClient http = new HttpClient(new DelegateHttpMessageHandler((request, _) =>
            {
                ordinaryCalls++;
                Assert.That(request.Headers.Authorization?.Parameter, Is.EqualTo("cws-session-fixture"));
                return Task.FromResult(ApiTestHttp.Json(HttpStatusCode.OK, UserJson));
            })) { Timeout = RequestTimeout };
            http.DefaultRequestHeaders.Add("X-Regular-Only", "ordinary-fixture");
            const string origin = "http://mattermost.example.invalid";
            Uri server = new Uri(origin + "/chat");
            using MattermostClient client = new MattermostClient(server, http, handler =>
            {
                handler.Proxy = new WebProxy(GetServerUrl(listener));
                handler.AllowAutoRedirect = true;
                handler.UseCookies = true;
                handler.CookieContainer.Add(server, new Cookie("MMAUTHTOKEN", "preexisting-fixture", "/"));
            });

            CwsLoginResult login = await client.LoginWithCwsTokenAsync("person@example.invalid", "cws-fixture", cancellationToken: timeout.Token);
            Assert.That(login.RedirectLocation?.OriginalString, Is.EqualTo("/boards"));
            Assert.That(await client.RunManualTestAsync("general", cancellationToken: timeout.Token), Is.EqualTo(new Uri("/unexpected", UriKind.Relative)));
            using JsonDocument payload = JsonDocument.Parse("{}");
            MattermostClientException? error = await Assert.ThrowsAsync<MattermostClientException>(
                () => client.PostCwsWebhookAsync("cloud-fixture", payload.RootElement, timeout.Token));
            Assert.That(error!.StatusCode, Is.EqualTo(HttpStatusCode.TemporaryRedirect));
            RemoteClusterPing ping = await client.PingRemoteClusterAsync(new RemoteClusterCredentials("peer-id", "peer-fixture"), timeout.Token);
            Assert.That(ping.ReceivedAt, Is.EqualTo(2));
            Assert.That(ordinaryCalls, Is.Zero);
            Assert.That((await client.GetMeAsync().WaitAsync(timeout.Token)).Id, Is.EqualTo(login.User.Id));
            Assert.That(ordinaryCalls, Is.EqualTo(1));

            IList<string> requests = await received;
            Assert.That(requests[0], Does.StartWith("POST " + origin + "/chat/api/v4/users/login/cws HTTP/1.1\r\n"));
            Assert.That(requests[1], Does.StartWith("GET " + origin + "/chat/api/v4/users/me HTTP/1.1\r\n"));
            Assert.That(requests[1], Does.Contain("\r\nAuthorization: Bearer cws-session-fixture\r\n"));
            Assert.That(requests[2], Does.StartWith("GET " + origin + "/chat/manualtest?test=general HTTP/1.1\r\n"));
            Assert.That(requests[3], Does.StartWith("POST " + origin + "/chat/api/v4/cloud/webhook HTTP/1.1\r\n"));
            Assert.That(requests[3], Does.Contain("\r\nX-Cloud-Token: cloud-fixture\r\n"));
            Assert.That(requests[4], Does.StartWith("POST " + origin + "/chat/api/v4/remotecluster/ping HTTP/1.1\r\n"));
            Assert.That(requests[4], Does.Contain("\r\nX-RemoteCluster-Token: peer-fixture\r\n"));
            Assert.That(requests.Where((_, index) => index != 1).All(request => !request.Contains("\r\nAuthorization:", StringComparison.OrdinalIgnoreCase)), Is.True);
            Assert.That(requests.All(request => !request.Contains("\r\nCookie:", StringComparison.OrdinalIgnoreCase) &&
                !request.Contains("\r\nX-Regular-Only:", StringComparison.OrdinalIgnoreCase)), Is.True);
        }

        [Test]
        public async Task ExternalTransportWithoutRestrictedConfigurationDoesNotSendRestrictedRequests()
        {
            using HttpClient http = new HttpClient(new DelegateHttpMessageHandler((_, _) =>
                throw new AssertionException("Restricted requests must not use the ordinary transport.")));
            using MattermostClient client = new MattermostClient("http://127.0.0.1:1", http);
            using JsonDocument payload = JsonDocument.Parse("{}");
            await Assert.ThrowsAsync<InvalidOperationException>(() => client.LoginWithCwsTokenAsync("fixture", "cws-fixture"));
            await Assert.ThrowsAsync<InvalidOperationException>(() => client.RunManualTestAsync("general"));
            await Assert.ThrowsAsync<InvalidOperationException>(() => client.PostCwsWebhookAsync("cloud-fixture", payload.RootElement));
            await Assert.ThrowsAsync<InvalidOperationException>(() => client.PingRemoteClusterAsync(new RemoteClusterCredentials("peer-id", "peer-fixture")));
        }

        [Test]
        public async Task DisposingClientDisposesOnlyTheOwnedRestrictedTransport()
        {
            using HttpClient http = new HttpClient(new DelegateHttpMessageHandler((_, _) =>
                Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)))) { Timeout = RequestTimeout };
            Uri server = new Uri("http://127.0.0.1:1");
            using MattermostClient client = new MattermostClient(server, "api-fixture", http, handler => handler.UseProxy = false);
            HttpClient restricted = client.RestrictedHttpClient;
            Assert.That(restricted.Timeout, Is.EqualTo(RequestTimeout));
            client.Dispose();
            await Assert.ThrowsAsync<ObjectDisposedException>(() => restricted.GetAsync(server));
            using HttpResponseMessage probe = await http.GetAsync(server);
            Assert.That(probe.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        }

        private static string GetServerUrl(TcpListener listener)
        {
            IPEndPoint address = (IPEndPoint)listener.LocalEndpoint;
            return "http://127.0.0.1:" + address.Port.ToString(CultureInfo.InvariantCulture);
        }

        private static string Response(string body, string headers = "")
        {
            return "HTTP/1.1 200 OK\r\nConnection: close\r\nContent-Type: application/json\r\nContent-Length: "
                + Encoding.UTF8.GetByteCount(body).ToString(CultureInfo.InvariantCulture) + "\r\n" + headers + "\r\n" + body;
        }

        private static async Task<IList<string>> ReceiveAsync(TcpListener listener, CancellationToken token, params string[] responses)
        {
            List<string> requests = new List<string>();
            foreach (string response in responses)
            {
                using TcpClient connection = await listener.AcceptTcpClientAsync(token);
                using NetworkStream stream = connection.GetStream();
                StringBuilder headers = new StringBuilder();
                byte[] next = new byte[1];
                while (!headers.ToString().EndsWith("\r\n\r\n", StringComparison.Ordinal))
                {
                    Assert.That(headers.Length, Is.LessThan(32768));
                    await stream.ReadExactlyAsync(next, token);
                    headers.Append((char)next[0]);
                }
                string? contentLength = headers.ToString().Split("\r\n")
                    .SingleOrDefault(line => line.StartsWith("Content-Length:", StringComparison.OrdinalIgnoreCase));
                int length = contentLength is null ? 0 : int.Parse(contentLength.Split(':', 2)[1], CultureInfo.InvariantCulture);
                byte[] body = new byte[length];
                await stream.ReadExactlyAsync(body, token);
                requests.Add(headers + Encoding.UTF8.GetString(body));
                await stream.WriteAsync(Encoding.UTF8.GetBytes(response), token);
            }
            return requests;
        }
    }
}
