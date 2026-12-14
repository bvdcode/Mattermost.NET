using Mattermost.Events;
using System.Net.WebSockets;

namespace Mattermost.Tests
{
    [TestFixture]
    internal class WebSocketLifecycleTests
    {
        private static readonly TimeSpan TestTimeout = TimeSpan.FromSeconds(10);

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
            DisconnectionEventArgs close = await disconnected.Task.WaitAsync(token);
            await client.StopReceivingAsync().WaitAsync(token);

            Assert.That(close.CloseStatus, Is.EqualTo(WebSocketCloseStatus.NormalClosure));
            Assert.That(close.CloseStatusDescription, Is.EqualTo("shutdown"));
            Assert.That(events, Is.EqualTo(new[] { "connected", "Typing" }));
        }
    }
}
