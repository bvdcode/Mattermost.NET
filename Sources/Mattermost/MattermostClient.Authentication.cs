using Mattermost.Constants;
using Mattermost.Exceptions;
using Mattermost.Models.Users;
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Mattermost
{
    public partial class MattermostClient
    {
        private bool _loginInProgress;

        private ClientSession ActiveSession => _session ?? throw new AuthorizationException("The session has ended.");

        /// <summary>
        /// Login with specified login identifier and password.
        /// </summary>
        /// <param name="username">Username or email.</param>
        /// <param name="password">Password.</param>
        /// <returns>Authorized <see cref="User"/> object.</returns>
        /// <exception cref="AuthorizationException">Throws if credentials are invalid or server response is not successful.</exception>
        /// <exception cref="ArgumentException">Throws if username or password is empty.</exception>
        public async Task<User> LoginAsync(string username, string password)
        {
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            {
                throw new ArgumentException("Username or password is empty");
            }
            if (!string.IsNullOrWhiteSpace(_apiKey))
            {
                throw new AuthorizationException("You cannot use API key and login with username/password at the same time");
            }

            return await RunLoginAsync(() => LoginWithPasswordAsync(username, password)).ConfigureAwait(false);
        }

        private async Task<User> LoginWithPasswordAsync(string username, string password)
        {
            var body = new
            {
                login_id = username,
                password
            };

            using HttpResponseMessage result = await SendHttpRequestAsync(
                HttpMethod.Post,
                Routes.Users + "/login",
                payload: body,
                requiresAuthorization: false).ConfigureAwait(false);

            if (!result.IsSuccessStatusCode)
            {
                throw new AuthorizationException("Login error, server response: " + result.StatusCode);
            }

            string token = ReadSessionToken(result);
            User user = await ReadAuthenticatedUserAsync(result).ConfigureAwait(false);
            SaveSession(user, token);
            return user;
        }

        /// <summary>
        /// Logout from server.
        /// </summary>
        /// <returns>Task representing logout operation.</returns>
        /// <exception cref="MattermostClientException">Throws if server response is not successful.</exception>
        public async Task LogoutAsync()
        {
            CheckDisposed();
            await CheckAuthorizedAsync().ConfigureAwait(false);
            ClientSession session = ActiveSession;

            using HttpResponseMessage response = await SendHttpRequestAsync(
                HttpMethod.Post,
                Routes.Users + "/logout",
                authorizationTokenOverride: session.Token).ConfigureAwait(false);

            if (response.StatusCode != System.Net.HttpStatusCode.OK)
            {
                throw new MattermostClientException("Logout error, server response: " + response.StatusCode);
            }

            await BeginReceiverStop(session).Completion.ConfigureAwait(false);
        }

        private async Task CheckAuthorizedAsync(CancellationToken cancellationToken = default)
        {
            if (_session is null)
            {
                ClientSession session = await ReadApiKeySessionAsync(cancellationToken).ConfigureAwait(false);
                cancellationToken.ThrowIfCancellationRequested();
                Interlocked.CompareExchange(ref _session, session, null);
            }
        }

        private async Task<ClientSession> ReadApiKeySessionAsync(CancellationToken cancellationToken)
        {
            CheckDisposed();
            string? apiKey = _apiKey;
            if (string.IsNullOrWhiteSpace(apiKey))
            {
                throw new AuthorizationException("Authorization token is not set - call LoginAsync first or use constructor with API key (Personal Access Token)");
            }

            using HttpResponseMessage result = await SendHttpRequestAsync(
                HttpMethod.Get,
                Routes.Users + "/me",
                requiresAuthorization: false,
                authorizationTokenOverride: apiKey,
                cancellationToken: cancellationToken).ConfigureAwait(false);

            if (!result.IsSuccessStatusCode)
            {
                throw new ApiKeyException("Login with API key error, server response: " + result.StatusCode);
            }

            User user = await ReadAuthenticatedUserAsync(result).ConfigureAwait(false);
            return new ClientSession(user, apiKey!);
        }

        private static async Task<User> ReadAuthenticatedUserAsync(HttpResponseMessage response)
        {
            string body = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            User? user = JsonSerializer.Deserialize<User>(body);
            if (user is null || string.IsNullOrWhiteSpace(user.Id))
            {
                throw new JsonException("Mattermost returned no authenticated user.");
            }
            return user;
        }

        private static string ReadSessionToken(HttpResponseMessage response)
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

        private void SaveSession(User user, string token)
        {
            lock (_sessionSync)
            {
                CheckDisposed();
                _session = new ClientSession(user, token);
            }
        }

        private Task<TResult> RunLoginAsync<TResult>(Func<Task<TResult>> login)
        {
            lock (_sessionSync)
            {
                CheckDisposed();
                CheckLoginNotInProgress();
                if (_receiverStop is object || (_receivingTokenSource is object && _receiverTask?.IsCompleted != true))
                {
                    throw new InvalidOperationException("Call StopReceivingAsync before starting a new session.");
                }
                _loginInProgress = true;
            }
            return CompleteAsync();

            async Task<TResult> CompleteAsync()
            {
                try
                {
                    return await login().ConfigureAwait(false);
                }
                finally
                {
                    lock (_sessionSync)
                    {
                        _loginInProgress = false;
                    }
                }
            }
        }

        private void CheckLoginNotInProgress()
        {
            if (_loginInProgress)
            {
                throw new InvalidOperationException("Wait for the current login operation to complete.");
            }
        }
    }
}
