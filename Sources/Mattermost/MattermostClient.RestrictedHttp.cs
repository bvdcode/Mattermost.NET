using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace Mattermost
{
    public partial class MattermostClient
    {
        private static readonly HttpClient DefaultRestrictedHttpClient = CreateRestrictedHttpClient();
        private readonly HttpClient? _configuredRestrictedHttpClient;

        /// <summary>Create a client with an external HTTP client and a dedicated handler for restricted requests.</summary>
        /// <param name="serverUri">Server URI with HTTP(S) scheme.</param>
        /// <param name="httpClient">External HTTP client for ordinary requests. The SDK does not dispose it.</param>
        /// <param name="configureRestrictedHttpHandler">Configures an SDK-owned handler. Redirects and cookies are always disabled.</param>
        public MattermostClient(Uri serverUri, HttpClient httpClient, Action<HttpClientHandler> configureRestrictedHttpHandler)
            : this(new ClientInitialization(ValidateServerUri(serverUri, nameof(serverUri)), null, ValidateHttpClient(httpClient),
                configureRestrictedHttpHandler ?? throw new ArgumentNullException(nameof(configureRestrictedHttpHandler))))
        {
        }

        /// <summary>Create a client with an API key, an external HTTP client, and a dedicated handler for restricted requests.</summary>
        /// <param name="serverUri">Server URI with HTTP(S) scheme.</param>
        /// <param name="apiKey">API key, such as a bot token or personal access token.</param>
        /// <param name="httpClient">External HTTP client for ordinary requests. The SDK does not dispose it.</param>
        /// <param name="configureRestrictedHttpHandler">Configures an SDK-owned handler. Redirects and cookies are always disabled.</param>
        public MattermostClient(Uri serverUri, string apiKey, HttpClient httpClient, Action<HttpClientHandler> configureRestrictedHttpHandler)
            : this(new ClientInitialization(ValidateServerUri(serverUri, nameof(serverUri)), ValidateApiKey(apiKey), ValidateHttpClient(httpClient),
                configureRestrictedHttpHandler ?? throw new ArgumentNullException(nameof(configureRestrictedHttpHandler))))
        {
        }

        internal virtual HttpClient RestrictedHttpClient => _configuredRestrictedHttpClient ?? (_ownsHttpClient
            ? DefaultRestrictedHttpClient
            : throw new InvalidOperationException("Restricted Mattermost requests require a dedicated HTTP handler when an external HttpClient is supplied."));

        private static HttpClient CreateRestrictedHttpClient(Action<HttpClientHandler>? configureHandler = null, TimeSpan? timeout = null)
        {
            HttpClientHandler? handler = new HttpClientHandler();
            try
            {
                configureHandler?.Invoke(handler);
                handler.AllowAutoRedirect = false;
                handler.UseCookies = false;
                HttpClient client = new HttpClient(handler);
                if (timeout.HasValue)
                {
                    client.Timeout = timeout.Value;
                }
                handler = null;
                return client;
            }
            finally
            {
                handler?.Dispose();
            }
        }

        private async Task<HttpResponseMessage> SendRestrictedHttpRequestAsync(HttpRequestMessage request, CancellationToken cancellationToken,
            bool useExtendedTimeout = false)
        {
            HttpClient transport = RestrictedHttpClient;
            using CancellationTokenSource? timeout = _ownsHttpClient && !useExtendedTimeout
                ? CancellationTokenSource.CreateLinkedTokenSource(cancellationToken)
                : null;
            timeout?.CancelAfter(TimeSpan.FromSeconds(DefaultHttpClientTimeoutSeconds));
            return await transport.SendAsync(request, timeout?.Token ?? cancellationToken).ConfigureAwait(false);
        }
    }
}
