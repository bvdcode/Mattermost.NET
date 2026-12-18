using Mattermost.Enums;
using Mattermost.Events;
using System.Net;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;

namespace Mattermost.Tests
{
    [TestFixture]
    internal class WebSocketLifecycleTests
    {
        private static readonly TimeSpan TestTimeout = TimeSpan.FromSeconds(10);

        [Test]
        public async Task ActiveReceiver_RejectsNewSessionsUntilStopped()
        {
            using CancellationTokenSource timeout = new CancellationTokenSource(TestTimeout);
            CancellationToken token = timeout.Token;
            using WebSocketTestServer server = new WebSocketTestServer();
            int logins = 0;
            using HttpClient http = new HttpClient(new DelegateHttpMessageHandler((_, _) =>
            {
                string id = ++logins == 1 ? "first" : "second";
                HttpResponseMessage response = ApiTestHttp.Json(HttpStatusCode.OK, JsonSerializer.Serialize(new { id }));
                response.Headers.Add("Token", id + "-session");
                return Task.FromResult(response);
            }));
            using MattermostClient client = new MattermostClient(server.Address, http);
            var connected = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var eventUser = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
            client.OnConnected += (_, _) => connected.TrySetResult();
            client.OnEventReceived += (_, e) => eventUser.TrySetResult(e.Client.CurrentUserInfo.Id);

            await client.LoginAsync("first", "fixture password");
            await client.StartReceivingAsync(token);
            using WebSocket peer = await server.AcceptAsync(token);
            int seq = await WebSocketTestServer.ReadChallengeAsync(peer, token);
            await Assert.ThrowsAsync<InvalidOperationException>(() => client.LoginAsync("second", "fixture password"));
            await WebSocketTestServer.SendAsync(peer, new { seq_reply = seq, status = "OK" }, token);
            await connected.Task.WaitAsync(token);
            Assert.That(client.IsConnected, Is.True);
            Assert.Throws<InvalidOperationException>(() => client.LoginWithDesktopTokenAsync("test"));
            Assert.Throws<InvalidOperationException>(() => client.LoginWithIntuneAsync("test"));
            await Assert.ThrowsAsync<InvalidOperationException>(() => client.LoginWithCwsTokenAsync("second", "test"));
            Assert.That(logins, Is.EqualTo(1));

            await WebSocketTestServer.SendAsync(peer, new { @event = "typing" }, token);
            Assert.That(await eventUser.Task.WaitAsync(token), Is.EqualTo("first"));
            await WebSocketTestServer.StopAsync(client, peer, token);
            await client.LoginWithDesktopTokenAsync("test");
            Assert.That(client.CurrentUserInfo.Id, Is.EqualTo("second"));
        }

        [Test]
        public async Task PostedEventsUseTheReceivingAccountForOwnMessageFiltering()
        {
            using CancellationTokenSource timeout = new CancellationTokenSource(TestTimeout);
            CancellationToken token = timeout.Token;
            using WebSocketTestServer server = new WebSocketTestServer();
            using HttpClient http = ApiTestHttp.Create((_, _) => throw new AssertionException("Unexpected request."));
            using MattermostClient client = new MattermostClient(server.Address + "/chat", "test-token", http);
            var delivered = new TaskCompletionSource<MessageEventArgs>(TaskCreationOptions.RunContinuationsAsynchronously);
            client.OnMessageReceived += (_, e) => delivered.TrySetResult(e);

            await client.StartReceivingAsync(token);
            using WebSocket peer = await server.AcceptAsync(token);
            int seq = await WebSocketTestServer.ReadChallengeAsync(peer, token);
            await SendPostAsync(peer, "user-1", token);
            await WebSocketTestServer.SendAsync(peer, new { seq_reply = seq, status = "OK" }, token);
            await SendPostAsync(peer, "other", token);
            MessageEventArgs other = await delivered.Task.WaitAsync(token);
            Assert.That(other.Message.Post.UserId, Is.EqualTo("other"));
            Assert.That(other.IsCurrentUser, Is.False);

            client.Options.IgnoreOwnMessages = false;
            delivered = new TaskCompletionSource<MessageEventArgs>(TaskCreationOptions.RunContinuationsAsynchronously);
            await SendPostAsync(peer, "user-1", token);
            Assert.That((await delivered.Task.WaitAsync(token)).IsCurrentUser, Is.True);
            await WebSocketTestServer.StopAsync(client, peer, token);
        }

        [TestCase("post_edited", MattermostEvent.PostEdited)]
        [TestCase("post_deleted", MattermostEvent.PostDeleted)]
        [TestCase("custom_ExamplePlugin_post_changed", MattermostEvent.Unknown)]
        [TestCase(null, MattermostEvent.Unknown)]
        public async Task NonPostedEvents_PreserveNameAndDataWithoutDispatchingNewMessages(string? name, MattermostEvent expected)
        {
            using CancellationTokenSource timeout = new CancellationTokenSource(TestTimeout);
            CancellationToken token = timeout.Token;
            using WebSocketTestServer server = new WebSocketTestServer();
            using HttpClient http = ApiTestHttp.Create((_, _) => throw new AssertionException("Unexpected request."));
            using MattermostClient client = new MattermostClient(server.Address + "/chat", "test-token", http);
            var received = new TaskCompletionSource<WebSocketEventArgs>(TaskCreationOptions.RunContinuationsAsynchronously);
            var message = new TaskCompletionSource<MessageEventArgs>(TaskCreationOptions.RunContinuationsAsynchronously);
            client.OnEventReceived += (_, e) => received.TrySetResult(e);
            client.OnMessageReceived += (_, e) => message.TrySetResult(e);

            await client.StartReceivingAsync(token);
            using WebSocket peer = await server.AcceptAsync(token);
            int seq = await WebSocketTestServer.ReadChallengeAsync(peer, token);
            await WebSocketTestServer.SendAsync(peer, new { seq_reply = seq, status = "OK" }, token);
            const string post = """{"id":"existing","user_id":"other"}""";
            await WebSocketTestServer.SendAsync(peer, new { @event = name, data = new { post } }, token);
            await SendPostAsync(peer, "new-author", token);

            WebSocketEventArgs update = await received.Task.WaitAsync(token);
            Assert.That(update.Event, Is.EqualTo(expected));
            Assert.That(update.EventName, Is.EqualTo(name));
            using JsonDocument data = JsonDocument.Parse(update.RawUpdateJson);
            Assert.That(data.RootElement.GetProperty("post").GetString(), Is.EqualTo(post));
            Assert.That((await message.Task.WaitAsync(token)).Message.Post.UserId, Is.EqualTo("new-author"));
            await WebSocketTestServer.StopAsync(client, peer, token);
        }

        [TestCase("user-1", true)]
        [TestCase("other", false)]
        public async Task StatusChangeKeepsItsOwnerDuringAndAfterLogout(string userId, bool expected)
        {
            using CancellationTokenSource timeout = new CancellationTokenSource(TestTimeout);
            CancellationToken token = timeout.Token;
            using WebSocketTestServer server = new WebSocketTestServer();
            using HttpClient http = ApiTestHttp.Create((_, _) => Task.FromResult(ApiTestHttp.Json(HttpStatusCode.OK, "{}")));
            using MattermostClient client = new MattermostClient(server.Address + "/chat", "test-token", http);
            var delivered = new TaskCompletionSource<UserStatusChangeEventArgs>(TaskCreationOptions.RunContinuationsAsynchronously);
            bool? duringLogout = null;
            client.OnStatusUpdated += (_, e) =>
            {
                e.CancellationToken.Register(() => duringLogout = e.IsCurrentUser);
                delivered.TrySetResult(e);
            };

            await client.StartReceivingAsync(token);
            using WebSocket peer = await server.AcceptAsync(token);
            int seq = await WebSocketTestServer.ReadChallengeAsync(peer, token);
            await WebSocketTestServer.SendAsync(peer, new { seq_reply = seq, status = "OK" }, token);
            await WebSocketTestServer.SendAsync(peer, new { @event = "status_change", data = new { user_id = userId, status = "away" } }, token);
            UserStatusChangeEventArgs change = await delivered.Task.WaitAsync(token);

            Assert.That(change.IsCurrentUser, Is.EqualTo(expected));
            await Task.WhenAll(client.LogoutAsync(), WebSocketTestServer.AcknowledgeCloseAsync(peer, token)).WaitAsync(token);
            Assert.That(duringLogout, Is.EqualTo(expected));
            Assert.That(change.IsCurrentUser, Is.EqualTo(expected));
        }

        [TestCase(true, false)]
        [TestCase(false, false)]
        [TestCase(false, true)]
        public async Task StopDuringEvent_SkipsMessageDispatch(bool logout, bool fromFilter)
        {
            using CancellationTokenSource timeout = new CancellationTokenSource(TestTimeout);
            CancellationToken token = timeout.Token;
            using WebSocketTestServer server = new WebSocketTestServer();
            using HttpClient http = ApiTestHttp.Create((_, _) => Task.FromResult(ApiTestHttp.Json(HttpStatusCode.OK, "{}")));
            using MattermostClient client = new MattermostClient(server.Address + "/chat", "test-token", http);
            var stopping = new TaskCompletionSource<Task>(TaskCreationOptions.RunContinuationsAsynchronously);
            if (fromFilter)
            {
                client.Options.IncomingMessageFilter = _ => stopping.TrySetResult(client.StopReceivingAsync());
            }
            else
            {
                client.OnEventReceived += (_, _) => stopping.TrySetResult(logout ? client.LogoutAsync() : client.StopReceivingAsync());
            }
            bool dispatched = false;
            client.OnMessageReceived += (_, _) => dispatched = true;

            await client.StartReceivingAsync(token);
            using WebSocket peer = await server.AcceptAsync(token);
            int seq = await WebSocketTestServer.ReadChallengeAsync(peer, token);
            await WebSocketTestServer.SendAsync(peer, new { seq_reply = seq, status = "OK" }, token);
            await SendPostAsync(peer, logout ? "user-1" : "other", token);
            await WebSocketTestServer.AcknowledgeCloseAsync(peer, token);
            await stopping.Task.Unwrap().WaitAsync(token);

            Assert.That(dispatched, Is.False);
        }

        private static ValueTask SendPostAsync(WebSocket peer, string userId, CancellationToken token)
        {
            string post = JsonSerializer.Serialize(new { user_id = userId });
            return WebSocketTestServer.SendAsync(peer, new { @event = "posted", data = new { post } }, token);
        }

        [TestCase("password")]
        [TestCase("desktop")]
        [TestCase("intune")]
        [TestCase("cws")]
        public async Task PendingLogin_RejectsReceiverAndOtherLoginsBeforeSendingAnotherRequest(string provider)
        {
            using CancellationTokenSource timeout = new CancellationTokenSource(TestTimeout);
            using WebSocketTestServer server = new WebSocketTestServer();
            var pending = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            int requests = 0;
            using HttpClient http = new HttpClient(new DelegateHttpMessageHandler(async (request, token) =>
            {
                if (++requests == 1)
                {
                    HttpResponseMessage original = ApiTestHttp.Json(HttpStatusCode.OK, """{"id":"first"}""");
                    original.Headers.Add("Token", "original-session");
                    return original;
                }
                if (request.RequestUri!.AbsolutePath.EndsWith("/login/cws", StringComparison.Ordinal))
                {
                    HttpResponseMessage redirect = new HttpResponseMessage(HttpStatusCode.Found);
                    redirect.Headers.Add("Token", "new-session");
                    return redirect;
                }
                await pending.Task.WaitAsync(token);
                HttpResponseMessage replacement = ApiTestHttp.Json(HttpStatusCode.OK, """{"id":"second"}""");
                replacement.Headers.Add("Token", "new-session");
                return replacement;
            }));
            using MattermostClient client = new RemoteProtocolTestClient(server.Address, http);
            await client.LoginAsync("first", "fixture password");
            Task login = provider switch
            {
                "password" => client.LoginAsync("second", "fixture password"),
                "desktop" => client.LoginWithDesktopTokenAsync("test"),
                "intune" => client.LoginWithIntuneAsync("test"),
                "cws" => client.LoginWithCwsTokenAsync("second", "test"),
                _ => throw new ArgumentOutOfRangeException(nameof(provider))
            };
            int before = requests;
            await Assert.ThrowsAsync<InvalidOperationException>(() => client.StartReceivingAsync(timeout.Token));
            await Assert.ThrowsAsync<InvalidOperationException>(() => client.LoginAsync("third", "fixture password").WaitAsync(timeout.Token));
            Assert.That(requests, Is.EqualTo(before));
            Assert.That(client.CurrentUserInfo.Id, Is.EqualTo("first"));
            pending.SetResult();
            await login.WaitAsync(timeout.Token);
            Assert.That(client.CurrentUserInfo.Id, Is.EqualTo("second"));
            await client.StartReceivingAsync(timeout.Token);
            using WebSocket peer = await server.AcceptAsync(timeout.Token);
            await client.StopReceivingAsync().WaitAsync(timeout.Token);
        }

        [Test]
        public async Task StopReceiving_CancelsAnInFlightUserLookup()
        {
            var lookup = new TaskCompletionSource<HttpResponseMessage>(TaskCreationOptions.RunContinuationsAsynchronously);
            using HttpClient http = new HttpClient(new DelegateHttpMessageHandler((_, token) => lookup.Task.WaitAsync(token)));
            using WebSocketTestServer server = new WebSocketTestServer();
            using MattermostClient client = new MattermostClient(server.Address, "test-token", http);
            Task start = client.StartReceivingAsync();

            await client.StopReceivingAsync().WaitAsync(TestTimeout);
            lookup.SetResult(ApiTestHttp.Json(HttpStatusCode.OK, """{"id":"original"}"""));

            await Assert.CatchAsync<OperationCanceledException>(() => start.WaitAsync(TestTimeout));
            Assert.That(client.IsConnected, Is.False);
        }

        [Test]
        public async Task StartReceiving_CancelsInitialUserLookup()
        {
            using CancellationTokenSource cancellation = new CancellationTokenSource();
            using HttpClient http = new HttpClient(new DelegateHttpMessageHandler(async (_, token) =>
            {
                await Task.Delay(Timeout.Infinite, token);
                throw new AssertionException("The user lookup should have been cancelled.");
            }));
            using MattermostClient client = ApiTestHttp.Client(http);
            Task start = client.StartReceivingAsync(cancellation.Token);
            await cancellation.CancelAsync();

            await Assert.CatchAsync<OperationCanceledException>(() => start.WaitAsync(TestTimeout));
            Assert.That(client.IsConnected, Is.False);
        }

        [TestCase(true)]
        [TestCase(false)]
        public async Task StopReceiving_DoesNotNeedAnAuthenticationReply(bool cancelToken)
        {
            using CancellationTokenSource timeout = new CancellationTokenSource(TestTimeout);
            using CancellationTokenSource cancellation = new CancellationTokenSource();
            using WebSocketTestServer server = new WebSocketTestServer();
            using HttpClient http = ApiTestHttp.Create((_, _) => throw new AssertionException("Unexpected request."));
            using MattermostClient client = new MattermostClient(server.Address + "/chat", "test-token", http);
            var disconnected = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            client.OnDisconnected += (_, _) => disconnected.TrySetResult();

            await client.StartReceivingAsync(cancellation.Token);
            using WebSocket peer = await server.AcceptAsync(timeout.Token);
            await WebSocketTestServer.ReadChallengeAsync(peer, timeout.Token);
            Assert.That(client.IsConnected, Is.False);
            if (cancelToken)
            {
                await cancellation.CancelAsync();
                await disconnected.Task.WaitAsync(timeout.Token);
            }
            await client.StopReceivingAsync().WaitAsync(timeout.Token);

            Assert.That(disconnected.Task.IsCompletedSuccessfully, Is.True);
            Assert.That(client.IsConnected, Is.False);
        }

        [Test]
        public async Task ConnectedHandlerFailure_DoesNotDropWebSocketEvents()
        {
            using CancellationTokenSource timeout = new CancellationTokenSource(TestTimeout);
            CancellationToken token = timeout.Token;
            using WebSocketTestServer server = new WebSocketTestServer();
            using HttpClient http = ApiTestHttp.Create((_, _) => throw new AssertionException("Unexpected request."));
            using MattermostClient client = new MattermostClient(server.Address + "/chat", "test-token", http);
            var received = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            client.OnConnected += (_, _) => throw new InvalidOperationException("Connection handler failed.");
            client.OnEventReceived += (_, _) => received.TrySetResult(true);
            client.OnDisconnected += (_, _) => received.TrySetResult(false);

            await client.StartReceivingAsync(token);
            using WebSocket peer = await server.AcceptAsync(token);
            int seq = await WebSocketTestServer.ReadChallengeAsync(peer, token);
            await WebSocketTestServer.SendAsync(peer, new { @event = "typing" }, token);
            await WebSocketTestServer.SendAsync(peer, new { seq_reply = seq, status = "OK" }, token);

            Assert.That(await received.Task.WaitAsync(token), Is.True);
            Assert.That(client.IsConnected, Is.True);
            await WebSocketTestServer.StopAsync(client, peer, token);
        }

        [TestCase("""{"event":42}""")]
        [TestCase("{")]
        [TestCase("null")]
        public async Task InvalidMessage_DoesNotDisconnectOrDropTheNextEvent(string invalidMessage)
        {
            using CancellationTokenSource timeout = new CancellationTokenSource(TestTimeout);
            CancellationToken token = timeout.Token;
            using WebSocketTestServer server = new WebSocketTestServer();
            using HttpClient http = ApiTestHttp.Create((_, _) => throw new AssertionException("Unexpected request."));
            using MattermostClient client = new MattermostClient(server.Address + "/chat", "test-token", http);
            var received = new TaskCompletionSource<MattermostEvent?>(TaskCreationOptions.RunContinuationsAsynchronously);
            client.OnEventReceived += (_, e) => received.TrySetResult(e.Event);
            client.OnDisconnected += (_, _) => received.TrySetResult(null);

            await client.StartReceivingAsync(token);
            using WebSocket peer = await server.AcceptAsync(token);
            int seq = await WebSocketTestServer.ReadChallengeAsync(peer, token);
            await WebSocketTestServer.SendAsync(peer, new { seq_reply = seq, status = "OK" }, token);
            await peer.SendAsync(Encoding.UTF8.GetBytes(invalidMessage).AsMemory(), WebSocketMessageType.Text, true, token);
            await WebSocketTestServer.SendAsync(peer, new { @event = "typing" }, token);

            Assert.That(await received.Task.WaitAsync(token), Is.EqualTo(MattermostEvent.Typing));
            Assert.That(client.IsConnected, Is.True);
            await WebSocketTestServer.StopAsync(client, peer, token);
        }

        [Test]
        public async Task AuthenticationFailure_DiscardsPendingEventsAndReconnects()
        {
            using CancellationTokenSource timeout = new CancellationTokenSource(TestTimeout);
            CancellationToken token = timeout.Token;
            using WebSocketTestServer server = new WebSocketTestServer();
            using HttpClient http = ApiTestHttp.Create((_, _) => throw new AssertionException("Unexpected request."));
            using MattermostClient client = new MattermostClient(server.Address + "/chat", "test-token", http);
            var events = new List<string>();
            var disconnected = new TaskCompletionSource<DisconnectionEventArgs>(TaskCreationOptions.RunContinuationsAsynchronously);
            client.OnConnected += (_, _) => events.Add("connected");
            client.OnEventReceived += (_, e) => events.Add(e.Event.ToString());
            client.OnDisconnected += (_, e) => disconnected.TrySetResult(e);

            await client.StartReceivingAsync(token);
            using WebSocket rejected = await server.AcceptAsync(token);
            int seq = await WebSocketTestServer.ReadChallengeAsync(rejected, token);
            await WebSocketTestServer.SendAsync(rejected, new { @event = "channel_viewed" }, token);
            await WebSocketTestServer.SendAsync(rejected, new { seq_reply = seq, status = "FAIL" }, token);
            await disconnected.Task.WaitAsync(token);
            Assert.That(events, Is.Empty);
            Assert.That(client.IsConnected, Is.False);

            disconnected = new TaskCompletionSource<DisconnectionEventArgs>(TaskCreationOptions.RunContinuationsAsynchronously);
            using WebSocket accepted = await server.AcceptAsync(token);
            seq = await WebSocketTestServer.ReadChallengeAsync(accepted, token);
            await WebSocketTestServer.SendAsync(accepted, new { @event = "typing" }, token);
            await WebSocketTestServer.SendAsync(accepted, new { seq_reply = seq, status = "OK" }, token);
            await accepted.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "shutdown", token);
            await WebSocketTestServer.ExpectCloseAsync(accepted, token);
            DisconnectionEventArgs close = await disconnected.Task.WaitAsync(token);
            await client.StopReceivingAsync().WaitAsync(token);

            Assert.That(close.CloseStatus, Is.EqualTo(WebSocketCloseStatus.NormalClosure));
            Assert.That(close.CloseStatusDescription, Is.EqualTo("shutdown"));
            Assert.That(events, Is.EqualTo(new[] { "connected", "Typing" }));
        }
    }
}
