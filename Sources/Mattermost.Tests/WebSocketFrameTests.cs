using Mattermost.Extensions;
using Mattermost.Models.Responses.Websocket;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;

namespace Mattermost.Tests
{
    [TestFixture]
    internal class WebSocketFrameTests
    {
        [Test]
        public async Task ReadChallenge_ReassemblesFragmentsLargerThanTheReceiveBuffer()
        {
            using MemoryStream wire = new MemoryStream();
            using WebSocket client = WebSocket.CreateFromStream(wire, false, null, Timeout.InfiniteTimeSpan);
            byte[] challenge = JsonSerializer.SerializeToUtf8Bytes(new
            {
                action = "authentication_challenge",
                data = new { token = new string('x', 4096) },
                seq = 42
            });
            await client.SendAsync(challenge.AsMemory(0, 5), WebSocketMessageType.Text, false, CancellationToken.None);
            await client.SendAsync(challenge.AsMemory(5), WebSocketMessageType.Text, true, CancellationToken.None);
            wire.Position = 0;
            using WebSocket server = WebSocket.CreateFromStream(wire, true, null, Timeout.InfiniteTimeSpan);

            Assert.That(await WebSocketTestServer.ReadChallengeAsync(server, CancellationToken.None), Is.EqualTo(42));
        }

        [Test]
        public async Task ReadChallenge_RejectsCloseBeforeTheFinalFragment()
        {
            using MemoryStream wire = new MemoryStream();
            using WebSocket client = WebSocket.CreateFromStream(wire, false, null, Timeout.InfiniteTimeSpan);
            await client.SendAsync("{"u8.ToArray().AsMemory(), WebSocketMessageType.Text, false, CancellationToken.None);
            await client.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, null, CancellationToken.None);
            wire.Position = 0;
            using WebSocket server = WebSocket.CreateFromStream(wire, true, null, Timeout.InfiniteTimeSpan);

            await Assert.ThrowsAsync<EndOfStreamException>(() => WebSocketTestServer.ReadChallengeAsync(server, CancellationToken.None));
        }

        [TestCase(0)]
        [TestCase(32768)]
        public async Task Receive_ReassemblesSplitUtf8AndLeavesTheNextMessageIntact(int padding)
        {
            using MemoryStream wire = new MemoryStream();
            using WebSocket server = WebSocket.CreateFromStream(wire, true, null, Timeout.InfiniteTimeSpan);
            string text = "✨" + new string('x', padding);
            byte[] bytes = Encoding.UTF8.GetBytes($$$"""{"event":"custom","data":{"text":"{{{text}}}"}}""");
            int split = Array.IndexOf(bytes, (byte)0xe2) + 1;
            await server.SendAsync(bytes.AsMemory(0, split), WebSocketMessageType.Text, false, CancellationToken.None);
            await server.SendAsync(bytes.AsMemory(split), WebSocketMessageType.Text, true, CancellationToken.None);
            await server.SendAsync("""{"event":"next"}"""u8.ToArray().AsMemory(), WebSocketMessageType.Text, true, CancellationToken.None);
            wire.Position = 0;
            using WebSocket client = WebSocket.CreateFromStream(wire, false, null, Timeout.InfiniteTimeSpan);

            WebsocketMessage message = await client.ReceiveAsync(CancellationToken.None);
            WebsocketMessage next = await client.ReceiveAsync(CancellationToken.None);

            using JsonDocument data = JsonDocument.Parse(message.Json);
            Assert.That(data.RootElement.GetProperty("text").GetString(), Is.EqualTo(text));
            Assert.That(next.EventText, Is.EqualTo("next"));
        }

        [Test]
        public async Task Receive_ReportsRemoteCloseEvenDuringAPartialMessage()
        {
            using MemoryStream wire = new MemoryStream();
            using WebSocket server = WebSocket.CreateFromStream(wire, true, null, Timeout.InfiniteTimeSpan);
            await server.SendAsync("{ "u8.ToArray().AsMemory(), WebSocketMessageType.Text, false, CancellationToken.None);
            await server.CloseOutputAsync(WebSocketCloseStatus.EndpointUnavailable, "shutdown", CancellationToken.None);
            wire.Position = 0;
            using WebSocket client = WebSocket.CreateFromStream(wire, false, null, Timeout.InfiniteTimeSpan);

            WebsocketMessage close = await client.ReceiveAsync(CancellationToken.None);

            Assert.That(close.MessageType, Is.EqualTo(WebSocketMessageType.Close));
            Assert.That(close.CloseStatus, Is.EqualTo(WebSocketCloseStatus.EndpointUnavailable));
            Assert.That(close.CloseStatusDescription, Is.EqualTo("shutdown"));
        }
    }
}
