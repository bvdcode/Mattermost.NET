namespace Mattermost.Tests
{
    internal class RecordingHttpClient(HttpMessageHandler handler) : HttpClient(handler)
    {
        internal List<string> Paths { get; } = [];

        public override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Paths.Add(request.RequestUri!.AbsolutePath);
            return base.SendAsync(request, cancellationToken);
        }
    }
}
