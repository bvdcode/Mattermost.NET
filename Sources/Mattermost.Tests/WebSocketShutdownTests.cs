using Mattermost.Exceptions;
using System.Net;
using System.Net.WebSockets;

namespace Mattermost.Tests
{
    [TestFixture]
    internal class WebSocketShutdownTests
    {
        private static readonly TimeSpan TestTimeout = TimeSpan.FromSeconds(10);

        [Test]
        public async Task ThrowingCancellationWaitsForDisconnectAndAllowsRestart()
        {
            using CancellationTokenSource timeout = new CancellationTokenSource(TestTimeout);
            CancellationToken token = timeout.Token;
            using WebSocketTestServer server = new WebSocketTestServer();
            using HttpClient http = ApiTestHttp.Create((_, _) => throw new AssertionException("Unexpected request."));
            using MattermostClient client = new MattermostClient(server.Address + "/chat", "test-token", http);
            var stopping = new TaskCompletionSource<Task>(TaskCreationOptions.RunContinuationsAsynchronously);
            var disconnected = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            bool completedInHandler = false;
            client.OnDisconnected += (_, _) => disconnected.TrySetResult();
            client.OnEventReceived += (_, e) =>
            {
                e.CancellationToken.Register(ThrowOnCancel);
                Task stop = client.StopReceivingAsync();
                completedInHandler = stop.IsCompleted;
                stopping.TrySetResult(stop);
            };

            await client.StartReceivingAsync(token);
            using WebSocket peer = await server.AcceptAsync(token);
            await SendEventAsync(peer, token);
            Task stop = await stopping.Task.WaitAsync(token);
            await WebSocketTestServer.AcknowledgeCloseAsync(peer, token);
            AggregateException? error = await Assert.ThrowsAsync<AggregateException>(() => stop.WaitAsync(token));
            Assert.That(error!.InnerException, Is.TypeOf<InvalidOperationException>());
            Assert.That(completedInHandler, Is.False);
            Assert.That(disconnected.Task.IsCompletedSuccessfully, Is.True);

            await client.StartReceivingAsync(token);
            using WebSocket second = await server.AcceptAsync(token);
            await WebSocketTestServer.ReadChallengeAsync(second, token);
            await client.StopReceivingAsync().WaitAsync(token);
        }

        [Test]
        public async Task LateUserLookupCannotPublishTheStoppedReceiversSession()
        {
            using CancellationTokenSource timeout = new CancellationTokenSource(TestTimeout);
            CancellationToken token = timeout.Token;
            var lookup = new TaskCompletionSource<HttpResponseMessage>(TaskCreationOptions.RunContinuationsAsynchronously);
            using WebSocketTestServer server = new WebSocketTestServer();
            using HttpClient http = new HttpClient(new DelegateHttpMessageHandler((_, _) => lookup.Task));
            using MattermostClient client = new MattermostClient(server.Address, "test-token", http);

            Task start = client.StartReceivingAsync(token);
            await client.StopReceivingAsync().WaitAsync(token);
            lookup.SetResult(ApiTestHttp.Json(HttpStatusCode.OK, """{"id":"stale"}"""));

            await Assert.CatchAsync<OperationCanceledException>(() => start.WaitAsync(token));
            Assert.Throws<AuthorizationException>(() => _ = client.CurrentUserInfo);
            Assert.That(client.IsConnected, Is.False);
        }

        [Test]
        public async Task ConcurrentStopsShareCompletionAndDoNotBlockDisposeDuringCancellation()
        {
            using CancellationTokenSource timeout = new CancellationTokenSource(TestTimeout);
            CancellationToken token = timeout.Token;
            using WebSocketTestServer server = new WebSocketTestServer();
            using HttpClient http = ApiTestHttp.Create((_, _) => throw new AssertionException("Unexpected request."));
            using MattermostClient client = new MattermostClient(server.Address + "/chat", "test-token", http);
            var registered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var cancelling = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            using ManualResetEventSlim release = new ManualResetEventSlim();
            client.OnEventReceived += (_, e) =>
            {
                e.CancellationToken.Register(() =>
                {
                    cancelling.TrySetResult();
                    release.Wait(token);
                    ThrowOnCancel();
                });
                registered.TrySetResult();
            };
            await client.StartReceivingAsync(token);
            using WebSocket peer = await server.AcceptAsync(token);
            await SendEventAsync(peer, token);
            await registered.Task.WaitAsync(token);

            Task first = Task.Run(client.StopReceivingAsync, token);
            await cancelling.Task.WaitAsync(token);
            Task second = client.StopReceivingAsync();
            try
            {
                Assert.That(second.IsCompleted, Is.False);
                await Task.Run(client.Dispose, token).WaitAsync(token);
                Assert.That(first.IsCompleted, Is.False);
            }
            finally
            {
                release.Set();
            }
            await WebSocketTestServer.AcknowledgeCloseAsync(peer, token);
            await Assert.ThrowsAsync<AggregateException>(() => first.WaitAsync(token));
            await Assert.ThrowsAsync<AggregateException>(() => second.WaitAsync(token));
        }

        [Test]
        public async Task DisposeClosesOwnedTransportEvenWhenCancellationThrows()
        {
            using CancellationTokenSource timeout = new CancellationTokenSource(TestTimeout);
            CancellationToken token = timeout.Token;
            using WebSocketTestServer server = new WebSocketTestServer();
            using HttpClient http = ApiTestHttp.Create((_, _) => throw new AssertionException("Unexpected request."));
            using MattermostClient client = new MattermostClient(new Uri(server.Address + "/chat"), "test-token", http, _ => { });
            HttpClient owned = client.RestrictedHttpClient;
            var registered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            client.OnEventReceived += (_, e) =>
            {
                e.CancellationToken.Register(ThrowOnCancel);
                registered.TrySetResult();
            };
            await client.StartReceivingAsync(token);
            using WebSocket peer = await server.AcceptAsync(token);
            await SendEventAsync(peer, token);
            await registered.Task.WaitAsync(token);

            Assert.Throws<AggregateException>(client.Dispose);
            await WebSocketTestServer.AcknowledgeCloseAsync(peer, token);
            Assert.DoesNotThrow(client.Dispose);
            Assert.Throws<ObjectDisposedException>(owned.CancelPendingRequests);
            Assert.DoesNotThrow(http.CancelPendingRequests);
        }

        private static void ThrowOnCancel() => throw new InvalidOperationException("Cancellation callback failed.");

        private static async Task SendEventAsync(WebSocket socket, CancellationToken token)
        {
            int seq = await WebSocketTestServer.ReadChallengeAsync(socket, token);
            await WebSocketTestServer.SendAsync(socket, new { seq_reply = seq, status = "OK" }, token);
            await WebSocketTestServer.SendAsync(socket, new { @event = "typing" }, token);
        }
    }
}
