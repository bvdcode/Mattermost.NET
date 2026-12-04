using Mattermost.Constants;
using Mattermost.Models.OAuth;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace Mattermost
{
    public partial class MattermostClient
    {
        /// <inheritdoc />
        public Task<OAuthClientRegistration> RegisterOAuthClientAsync(IReadOnlyCollection<string> redirectUris, string? clientName = null,
            string? clientUri = null, string? tokenEndpointAuthMethod = null, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            List<string> callbacks = PrepareStringBatch(redirectUris, nameof(redirectUris));
            Dictionary<string, object> body = new Dictionary<string, object> { ["redirect_uris"] = callbacks };
            AddIfNotEmpty(body, "client_name", clientName);
            AddIfNotEmpty(body, "client_uri", clientUri);
            AddIfNotEmpty(body, "token_endpoint_auth_method", tokenEndpointAuthMethod);
            return SendRequestAsync<OAuthClientRegistration>(HttpMethod.Post, Routes.OAuthApps + "/register", body, cancellationToken,
                requiresAuthorization: false);
        }
    }
}
