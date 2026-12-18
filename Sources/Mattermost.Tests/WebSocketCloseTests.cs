using Mattermost.Events;
using System.Net;
using System.Net.WebSockets;

namespace Mattermost.Tests
{
    [TestFixture]
    internal class WebSocketCloseTests
    {
        private static readonly TimeSpan TestTimeout = TimeSpan.FromSeconds(10);

        [Test]
        public async Task StopWhileRestartingCancelsThePendingReceiver([Values] bool logout)
        {
            using CancellationTokenSource timeout = new CancellationTokenSource(TestTimeout);
            CancellationToken token = timeout.Token;
            using WebSocketTestServer server = new WebSocketTestServer();
            using HttpClient http = ApiTestHttp.Create((_, _) => Task.FromResult(ApiTestHttp.Json(HttpStatusCode.OK, "{}")));
            using MattermostClient client = new MattermostClient(server.Address + "/chat", "test-token", http);

            await client.StartReceivingAsync(token);
            using WebSocket peer = await server.AcceptAsync(token);
            await AuthenticateAsync(client, peer, token);

            Task restart = client.StartReceivingAsync(token);
            await WebSocketTestServer.ExpectCloseAsync(peer, token);
            Task stop = logout ? client.LogoutAsync() : client.StopReceivingAsync();
            await peer.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, null, token);
            await stop.WaitAsync(token);

            await Assert.CatchAsync<OperationCanceledException>(() => restart.WaitAsync(TestTimeout));
            Assert.That(client.IsConnected, Is.False);
            await client.StartReceivingAsync(token);
            using WebSocket next = await server.AcceptAsync(token);
            await AuthenticateAsync(client, next, token);
            await WebSocketTestServer.StopAsync(client, next, token);
        }

        [Test]
        public async Task OnlyTheLatestRestartConnectsAfterClose([Values] bool restartAgain)
        {
            using CancellationTokenSource timeout = new CancellationTokenSource(TestTimeout);
            CancellationToken token = timeout.Token;
            using WebSocketTestServer server = new WebSocketTestServer();
            using HttpClient http = ApiTestHttp.Create((_, _) => throw new AssertionException("Unexpected request."));
            using MattermostClient client = new MattermostClient(server.Address + "/chat", "test-token", http);
            await client.StartReceivingAsync(token);
            using WebSocket peer = await server.AcceptAsync(token);
            await AuthenticateAsync(client, peer, token);

            Task first = client.StartReceivingAsync(token);
            await WebSocketTestServer.ExpectCloseAsync(peer, token);
            Task latest = restartAgain ? client.StartReceivingAsync(token) : first;
            Assert.That(latest.IsCompleted, Is.False);
            await peer.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, null, token);
            if (restartAgain)
            {
                await Assert.CatchAsync<OperationCanceledException>(() => first.WaitAsync(TestTimeout));
            }
            await latest.WaitAsync(token);
            using WebSocket next = await server.AcceptAsync(token);
            await AuthenticateAsync(client, next, token);
            await WebSocketTestServer.StopAsync(client, next, token);
        }

        private static async Task AuthenticateAsync(MattermostClient client, WebSocket peer, CancellationToken token)
        {
            var connected = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            client.OnConnected += (_, _) => connected.TrySetResult();
            int seq = await WebSocketTestServer.ReadChallengeAsync(peer, token);
            await WebSocketTestServer.SendAsync(peer, new { seq_reply = seq, status = "OK" }, token);
            await connected.Task.WaitAsync(token);
        }

        [Test]
        public async Task CancellationSkipsPendingEventsAndWaitsForTheServersClose()
        {
            using CancellationTokenSource timeout = new CancellationTokenSource(TestTimeout);
            CancellationToken token = timeout.Token;
            using CancellationTokenSource cancellation = new CancellationTokenSource();
            using WebSocketTestServer server = new WebSocketTestServer();
            using HttpClient http = ApiTestHttp.Create((_, _) => throw new AssertionException("Unexpected request."));
            using MattermostClient client = new MattermostClient(server.Address + "/chat", "test-token", http);
            int events = 0;
            var disconnects = new List<DisconnectionEventArgs>();
            client.OnConnected += (_, _) => cancellation.Cancel();
            client.OnEventReceived += (_, _) => events++;
            client.OnDisconnected += (_, e) => disconnects.Add(e);

            await client.StartReceivingAsync(cancellation.Token);
            using WebSocket peer = await server.AcceptAsync(token);
            int seq = await WebSocketTestServer.ReadChallengeAsync(peer, token);
            await WebSocketTestServer.SendAsync(peer, new { @event = "typing" }, token);
            await WebSocketTestServer.SendAsync(peer, new { seq_reply = seq, status = "OK" }, token);
            await WebSocketTestServer.ExpectCloseAsync(peer, token);

            Task stop = client.StopReceivingAsync();
            Assert.That(stop.IsCompleted, Is.False);
            Assert.That(client.IsConnected, Is.False);
            await peer.CloseOutputAsync(WebSocketCloseStatus.EndpointUnavailable, "maintenance", token);
            await stop.WaitAsync(token);

            Assert.That(events, Is.Zero);
            Assert.That(disconnects, Has.Count.EqualTo(1));
            Assert.That(disconnects[0].CloseStatus, Is.EqualTo(WebSocketCloseStatus.EndpointUnavailable));
            Assert.That(disconnects[0].CloseStatusDescription, Is.EqualTo("maintenance"));
        }

        [Test]
        public async Task PeerClosingAtTheSameTimePreservesItsReasonAndDropsInFlightData()
        {
            using CancellationTokenSource timeout = new CancellationTokenSource(TestTimeout);
            CancellationToken token = timeout.Token;
            using WebSocketTestServer server = new WebSocketTestServer();
            using HttpClient http = ApiTestHttp.Create((_, _) => throw new AssertionException("Unexpected request."));
            using MattermostClient client = new MattermostClient(server.Address + "/chat", "test-token", http);
            var disconnects = new List<DisconnectionEventArgs>();
            int events = 0;
            client.OnEventReceived += (_, _) => events++;
            client.OnDisconnected += (_, e) => disconnects.Add(e);

            await client.StartReceivingAsync(token);
            using WebSocket peer = await server.AcceptAsync(token);
            await AuthenticateAsync(client, peer, token);

            Task stop = client.StopReceivingAsync();
            await WebSocketTestServer.SendAsync(peer, new { @event = "typing" }, token);
            await peer.CloseOutputAsync(WebSocketCloseStatus.EndpointUnavailable, "shutdown", token);
            await WebSocketTestServer.ExpectCloseAsync(peer, token);
            peer.Dispose();
            await stop.WaitAsync(token);

            Assert.That(events, Is.Zero);
            Assert.That(disconnects, Has.Count.EqualTo(1));
            Assert.That(disconnects[0].CloseStatus, Is.EqualTo(WebSocketCloseStatus.EndpointUnavailable));
            Assert.That(disconnects[0].CloseStatusDescription, Is.EqualTo("shutdown"));
        }

        [Test]
        public async Task SilentPeerCannotBlockShutdownOrReportANormalClose()
        {
            using CancellationTokenSource timeout = new CancellationTokenSource(TestTimeout);
            CancellationToken token = timeout.Token;
            using WebSocketTestServer server = new WebSocketTestServer();
            using HttpClient http = ApiTestHttp.Create((_, _) => throw new AssertionException("Unexpected request."));
            using MattermostClient client = new MattermostClient(server.Address + "/chat", "test-token", http);
            var disconnected = new TaskCompletionSource<DisconnectionEventArgs>(TaskCreationOptions.RunContinuationsAsynchronously);
            client.OnDisconnected += (_, e) => disconnected.TrySetResult(e);

            await client.StartReceivingAsync(token);
            using WebSocket peer = await server.AcceptAsync(token);
            await AuthenticateAsync(client, peer, token);

            Task stop = client.StopReceivingAsync();
            await WebSocketTestServer.ExpectCloseAsync(peer, token);
            await stop.WaitAsync(token);
            DisconnectionEventArgs close = await disconnected.Task.WaitAsync(token);

            Assert.That(close.CloseStatus, Is.Null);
            Assert.That(close.CloseStatusDescription, Does.Contain("timed out"));
            Assert.That(client.IsConnected, Is.False);
        }
    }
}
