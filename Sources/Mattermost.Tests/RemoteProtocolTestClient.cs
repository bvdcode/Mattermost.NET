namespace Mattermost.Tests
{
    internal class RemoteProtocolTestClient : MattermostClient
    {
        internal RemoteProtocolTestClient(HttpClient transport)
            : base("https://mattermost.example/chat", "ordinary-user-fixture", transport)
        {
            RestrictedHttpClient = transport;
        }

        internal override HttpClient RestrictedHttpClient { get; }
    }
}
