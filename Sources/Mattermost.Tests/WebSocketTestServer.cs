using System.Buffers;
using System.Net;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Mattermost.Tests
{
    internal class WebSocketTestServer : IDisposable
    {
        private readonly TcpListener _listener = new TcpListener(IPAddress.Loopback, 0);

        public string Address => $"http://{_listener.LocalEndpoint}";

        public WebSocketTestServer()
        {
            _listener.Start();
        }

        internal async Task<WebSocket> AcceptAsync(CancellationToken token)
        {
            const string webSocketGuid = "258EAFA5-E914-47DA-95CA-C5AB0DC85B11";
            const string keyHeader = "Sec-WebSocket-Key:";
            Socket socket = await _listener.AcceptSocketAsync(token);
            NetworkStream stream = new NetworkStream(socket, ownsSocket: true);
            using StreamReader reader = new StreamReader(stream, Encoding.ASCII, leaveOpen: true);
            string? key = null;
            while (await reader.ReadLineAsync(token) is { Length: > 0 } line)
            {
                if (line.StartsWith(keyHeader, StringComparison.OrdinalIgnoreCase))
                {
                    key = line[keyHeader.Length..].Trim();
                }
            }
            Assert.That(key, Is.Not.Null);
            string accept = Convert.ToBase64String(SHA1.HashData(Encoding.ASCII.GetBytes(key + webSocketGuid)));
            string upgrade = "HTTP/1.1 101 Switching Protocols\r\nUpgrade: websocket\r\nConnection: Upgrade\r\n"
                + $"Sec-WebSocket-Accept: {accept}\r\n\r\n";
            await stream.WriteAsync(Encoding.ASCII.GetBytes(upgrade), token);
            return WebSocket.CreateFromStream(stream, true, null, Timeout.InfiniteTimeSpan);
        }

        internal static async Task<int> ReadChallengeAsync(WebSocket socket, CancellationToken token)
        {
            var buffer = new ArrayBufferWriter<byte>();
            ValueWebSocketReceiveResult result;
            do
            {
                result = await socket.ReceiveAsync(buffer.GetMemory(), token);
                if (result.MessageType == WebSocketMessageType.Close)
                {
                    throw new EndOfStreamException("The client closed the WebSocket before completing the authentication challenge.");
                }
                buffer.Advance(result.Count);
            }
            while (!result.EndOfMessage);

            using JsonDocument challenge = JsonDocument.Parse(buffer.WrittenMemory);
            Assert.That(challenge.RootElement.GetProperty("action").GetString(), Is.EqualTo("authentication_challenge"));
            return challenge.RootElement.GetProperty("seq").GetInt32();
        }

        internal static ValueTask SendAsync(WebSocket socket, object payload, CancellationToken token) =>
            socket.SendAsync(JsonSerializer.SerializeToUtf8Bytes(payload).AsMemory(), WebSocketMessageType.Text, true, token);

        internal static async Task ExpectCloseAsync(WebSocket socket, CancellationToken token)
        {
            ValueWebSocketReceiveResult result = await socket.ReceiveAsync(new byte[128].AsMemory(), token);
            Assert.That(result.MessageType, Is.EqualTo(WebSocketMessageType.Close));
            Assert.That(socket.CloseStatus, Is.EqualTo(WebSocketCloseStatus.NormalClosure));
        }

        internal static async Task AcknowledgeCloseAsync(WebSocket socket, CancellationToken token)
        {
            await ExpectCloseAsync(socket, token);
            await socket.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, null, token);
        }

        internal static Task StopAsync(MattermostClient client, WebSocket socket, CancellationToken token) =>
            Task.WhenAll(client.StopReceivingAsync(), AcknowledgeCloseAsync(socket, token)).WaitAsync(token);

        public void Dispose() => _listener.Dispose();
    }
}
