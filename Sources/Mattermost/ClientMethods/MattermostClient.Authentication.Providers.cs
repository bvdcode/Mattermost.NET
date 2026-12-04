using Mattermost.Constants;
using Mattermost.Exceptions;
using Mattermost.Models.Users;
using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Mattermost
{
    public partial class MattermostClient
    {
        /// <inheritdoc />
        public Task<User> LoginWithDesktopTokenAsync(string token, string? deviceId = null, CancellationToken cancellationToken = default)
        {
            CheckProviderLoginAllowed();
            ThrowIfWhiteSpace(token, nameof(token));
            Dictionary<string, string> body = new Dictionary<string, string> { ["token"] = token };
            AddLoginValue(body, "device_id", deviceId);
            return LoginUsingProviderAsync(Routes.Users + "/login/desktop_token", body, cancellationToken);
        }

        /// <inheritdoc />
        public Task<User> LoginWithIntuneAsync(string accessToken, string? deviceId = null, string? voIpDeviceId = null,
            CancellationToken cancellationToken = default)
        {
            CheckProviderLoginAllowed();
            ThrowIfWhiteSpace(accessToken, nameof(accessToken));
            Dictionary<string, string> body = new Dictionary<string, string> { ["access_token"] = accessToken };
            AddLoginValue(body, "device_id", deviceId);
            AddLoginValue(body, "voip_device_id", voIpDeviceId);
            return LoginUsingProviderAsync(Routes.IntuneLogin, body, cancellationToken);
        }

        /// <inheritdoc />
        public async Task<CwsLoginResult> LoginWithCwsTokenAsync(string loginId, string cwsToken, string? campaign = null, string? useCase = null,
            CancellationToken cancellationToken = default)
        {
            CheckProviderLoginAllowed();
            ThrowIfWhiteSpace(loginId, nameof(loginId));
            ThrowIfWhiteSpace(cwsToken, nameof(cwsToken));
            Dictionary<string, string> values = new Dictionary<string, string>
            {
                ["login_id"] = loginId.Trim(),
                ["cws_token"] = cwsToken
            };
            AddLoginValue(values, "utm_campaign", campaign);
            AddLoginValue(values, "use_case", useCase);
            string route = Routes.Users + "/login/cws";
            using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, BuildRequestUri(route))
            {
                Content = new FormUrlEncodedContent(values)
            };
            using HttpResponseMessage response = await SendRestrictedHttpRequestAsync(request, cancellationToken).ConfigureAwait(false);
            if (response.StatusCode != HttpStatusCode.Found)
            {
                string body = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                throw CreateRequestException(response, body, HttpMethod.Post, route);
            }
            string token = ReadProviderSessionToken(response);
            string profileRoute = Routes.Users + "/me";
            using HttpRequestMessage profileRequest = new HttpRequestMessage(HttpMethod.Get, BuildRequestUri(profileRoute));
            profileRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            using HttpResponseMessage profile = await SendRestrictedHttpRequestAsync(profileRequest, cancellationToken).ConfigureAwait(false);
            User user = await ReadProviderUserAsync(profile, HttpMethod.Get, profileRoute).ConfigureAwait(false);
            SaveProviderSession(user, token);
            return new CwsLoginResult { User = user, RedirectLocation = response.Headers.Location };
        }

        /// <inheritdoc />
        public Task<SsoSessionTokens> ExchangeSsoLoginCodeAsync(string loginCode, string codeVerifier, string state,
            CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            ThrowIfWhiteSpace(loginCode, nameof(loginCode));
            ThrowIfWhiteSpace(codeVerifier, nameof(codeVerifier));
            ThrowIfWhiteSpace(state, nameof(state));
            return SendRequestAsync<SsoSessionTokens>(HttpMethod.Post, Routes.Users + "/login/sso/code-exchange",
                new { login_code = loginCode, code_verifier = codeVerifier, state }, cancellationToken, requiresAuthorization: false);
        }

        /// <inheritdoc />
        public Task<LoginAuthenticationType> GetLoginTypeAsync(string loginId, string? userId = null, string? deviceId = null,
            CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            ThrowIfWhiteSpace(loginId, nameof(loginId));
            Dictionary<string, string> body = new Dictionary<string, string> { ["login_id"] = loginId.Trim() };
            AddLoginValue(body, "id", userId);
            AddLoginValue(body, "device_id", deviceId);
            return SendRequestAsync<LoginAuthenticationType>(HttpMethod.Post, Routes.Users + "/login/type", body, cancellationToken,
                requiresAuthorization: false);
        }

        /// <inheritdoc />
        public async Task<string> SwitchLoginMethodAsync(LoginMethodSwitch request, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            if (request is null)
            {
                throw new ArgumentNullException(nameof(request));
            }
            ThrowIfWhiteSpace(request.CurrentService, nameof(request.CurrentService));
            ThrowIfWhiteSpace(request.NewService, nameof(request.NewService));
            string current = request.CurrentService.Trim();
            string next = request.NewService.Trim();
            Dictionary<string, string> body = new Dictionary<string, string> { ["current_service"] = current, ["new_service"] = next };
            AddLoginValue(body, "email", request.Email);
            AddLoginValue(body, "password", request.Password);
            AddLoginValue(body, "new_password", request.NewPassword);
            AddLoginValue(body, "mfa_code", request.MfaCode);
            AddLoginValue(body, "ldap_id", request.LdapId);
            bool needsSession = next == "email" &&
                (current == "saml" || current == "gitlab" || current == "google" || current == "office365" || current == "openid");
            JsonElement result = await SendRequestAsync<JsonElement>(HttpMethod.Post, Routes.Users + "/login/switch", body,
                cancellationToken, requiresAuthorization: needsSession).ConfigureAwait(false);
            if (result.ValueKind != JsonValueKind.Object || !result.TryGetProperty("follow_link", out JsonElement link)
                || link.ValueKind != JsonValueKind.String)
            {
                throw new JsonException("Mattermost returned no follow_link field.");
            }
            return link.GetString()!;
        }

        private async Task<User> LoginUsingProviderAsync(string route, Dictionary<string, string> body, CancellationToken cancellationToken)
        {
            using HttpResponseMessage response = await SendHttpRequestAsync(HttpMethod.Post, route, body, requiresAuthorization: false,
                cancellationToken: cancellationToken).ConfigureAwait(false);
            User user = await ReadProviderUserAsync(response, HttpMethod.Post, route).ConfigureAwait(false);
            string token = ReadProviderSessionToken(response);
            SaveProviderSession(user, token);
            return user;
        }

        private async Task<User> ReadProviderUserAsync(HttpResponseMessage response, HttpMethod method, string route)
        {
            string body = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                throw CreateRequestException(response, body, method, route);
            }
            User? user = JsonSerializer.Deserialize<User>(body);
            if (user is null || string.IsNullOrWhiteSpace(user.Id))
            {
                throw new JsonException("Mattermost returned no authenticated user.");
            }
            return user;
        }

        private static string ReadProviderSessionToken(HttpResponseMessage response)
        {
            if (response.Headers.TryGetValues("Token", out IEnumerable<string>? values))
            {
                foreach (string value in values)
                {
                    if (!string.IsNullOrWhiteSpace(value))
                    {
                        return value;
                    }
                }
            }
            throw new AuthorizationException("Mattermost did not issue a session token.");
        }

        private void SaveProviderSession(User user, string token)
        {
            _cachedUserInfo = user.MemberwiseClone();
            _accessToken = token;
        }

        private void CheckProviderLoginAllowed()
        {
            CheckDisposed();
            if (!string.IsNullOrWhiteSpace(_apiKey))
            {
                throw new AuthorizationException("Provider login cannot be used with a client configured with an API key.");
            }
        }

        private static void AddLoginValue(Dictionary<string, string> body, string key, string? value)
        {
            if (value is string supplied)
            {
                body.Add(key, supplied);
            }
        }
    }
}
