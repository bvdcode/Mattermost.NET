using Mattermost.Events;
using Mattermost.Models.Users;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace Mattermost
{
    /// <summary>
    /// Mattermost client interface.
    /// </summary>
    public interface IMattermostClient :
        IMattermostGroupsClient,
        IMattermostUsersClient,
        IMattermostPostsClient,
        IMattermostAccessControlClient,
        IMattermostRecapsClient,
        IMattermostContentFlaggingClient,
        IMattermostChannelsClient,
        IMattermostCloudClient,
        IMattermostRemoteClustersClient,
        IMattermostTeamsClient,
        IMattermostFilesClient,
        IMattermostIntegrationsClient,
        IMattermostEmojisClient,
        IMattermostPropertiesClient,
        IMattermostRetentionClient,
        IMattermostSystemClient
    {
        /// <summary>
        /// Specifies whether the client is connected to the server with WebSocket.
        /// </summary>
        bool IsConnected { get; }

        /// <summary>
        /// User information.
        /// </summary>
        User CurrentUserInfo { get; }

        /// <summary>
        /// Base server address.
        /// </summary>
        Uri ServerAddress { get; }

        /// <summary>
        /// Occurs when the WebSocket connection is successfully established.
        /// </summary>
        event EventHandler<ConnectionEventArgs>? OnConnected;

        /// <summary>
        /// Occurs when the WebSocket is disconnected, either by the client or the server.
        /// </summary>
        event EventHandler<DisconnectionEventArgs>? OnDisconnected;

        /// <summary>
        /// Event called in independent thread when new message received.
        /// </summary>
        event EventHandler<MessageEventArgs>? OnMessageReceived;

        /// <summary>
        /// Event callen in independent thread when log message created.
        /// </summary>
        event EventHandler<LogEventArgs>? OnLogMessage;

        /// <summary>
        /// Create receiver <see cref="Task"/> with websocket polling.
        /// </summary>
        /// <returns> Receiver task. </returns>
        Task StartReceivingAsync(CancellationToken cancellationToken = default);

        /// <summary>
        /// Stop receiving messages.
        /// </summary>
        Task StopReceivingAsync();

        /// <summary>
        /// Login with specified login identifier and password.
        /// </summary>
        /// <param name="username">Username or email.</param>
        /// <param name="password">Password.</param>
        /// <returns>Authorized <see cref="User"/> object.</returns>
        Task<User> LoginAsync(string username, string password);

        /// <summary>Sign in using a short-lived desktop token issued by Mattermost for an OAuth or SAML account.</summary>
        Task<User> LoginWithDesktopTokenAsync(string token, string? deviceId = null, CancellationToken cancellationToken = default);

        /// <summary>Sign in using an Entra ID access token issued for the configured Intune application.</summary>
        /// <remarks>Requires an eligible Mattermost Enterprise license and Intune MAM configuration.</remarks>
        Task<User> LoginWithIntuneAsync(string accessToken, string? deviceId = null, string? voIpDeviceId = null,
            CancellationToken cancellationToken = default);

        /// <summary>Sign in to a Cloud workspace with a genuine CWS-issued token.</summary>
        /// <remarks>Uses a transport that does not follow redirects or retain cookies. Requires a supporting Cloud license. A redirect without a session token is not a successful login.</remarks>
        Task<CwsLoginResult> LoginWithCwsTokenAsync(string loginId, string cwsToken, string? campaign = null, string? useCase = null,
            CancellationToken cancellationToken = default);

        /// <summary>Exchange a one-time SSO login code and its original verifier and state for native session tokens.</summary>
        /// <remarks>Uses Mattermost's deprecated mobile exchange route and does not change this client's session. Prefer the direct SSO callback for new clients. Treat both returned values as credentials.</remarks>
        Task<SsoSessionTokens> ExchangeSsoLoginCodeAsync(string loginCode, string codeVerifier, string state,
            CancellationToken cancellationToken = default);

        /// <summary>Query Mattermost's guest magic-link login flow without a session.</summary>
        /// <remarks>Can send a magic link email to an enabled guest. An empty service does not identify a particular provider or confirm an account exists.</remarks>
        Task<LoginAuthenticationType> GetLoginTypeAsync(string loginId, string? userId = null, string? deviceId = null,
            CancellationToken cancellationToken = default);

        /// <summary>Request a change to the login method for an account using Mattermost's native provider names.</summary>
        /// <remarks>Switching from OAuth or SAML to email requires a current non-OAuth Mattermost session. For a transition that returns a provider link, supply a cookie-enabled HTTP transport and complete the flow in that same cookie context. The SDK does not follow the link.</remarks>
        /// <returns>The link the caller must follow, or an empty string when no follow-up is required.</returns>
        Task<string> SwitchLoginMethodAsync(LoginMethodSwitch request, CancellationToken cancellationToken = default);

        /// <summary>
        /// Logout from server.
        /// </summary>
        /// <returns> Task representing logout operation. </returns>
        Task LogoutAsync();
    }
}
