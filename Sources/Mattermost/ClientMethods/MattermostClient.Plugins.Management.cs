using Mattermost.Constants;
using Mattermost.Models.Plugins;
using System;
using System.IO;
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
        public async Task<PluginManifest> UploadPluginAsync(string fileName, Stream bundle, bool force = false,
            CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            if (string.IsNullOrWhiteSpace(fileName))
            {
                throw new ArgumentException("A plugin bundle filename is required.", nameof(fileName));
            }
            if (bundle is null)
            {
                throw new ArgumentNullException(nameof(bundle));
            }
            if (!bundle.CanRead)
            {
                throw new ArgumentException("The plugin bundle must be readable.", nameof(bundle));
            }
            cancellationToken.ThrowIfCancellationRequested();
            using MultipartFormDataContent form = new MultipartFormDataContent();
            using StreamContent file = new StreamContent(bundle);
            file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
            form.Add(file, "plugin", fileName.Trim());
            if (force)
            {
                form.Add(new StringContent("true"), "force");
            }
            using HttpResponseMessage response = await SendHttpRequestAsync(HttpMethod.Post, Routes.CorePlugins,
                content: form, cancellationToken: cancellationToken).ConfigureAwait(false);
            return await ReadInstalledPluginAsync(response, Routes.CorePlugins).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<PluginManifest> InstallPluginFromUrlAsync(string downloadUrl, bool force = false,
            CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            if (string.IsNullOrWhiteSpace(downloadUrl) || !Uri.TryCreate(downloadUrl.Trim(), UriKind.Absolute, out Uri url)
                || (url.Scheme != Uri.UriSchemeHttp && url.Scheme != Uri.UriSchemeHttps) || string.IsNullOrWhiteSpace(url.Host))
            {
                throw new ArgumentException("The download URL must be an absolute HTTP or HTTPS URL.", nameof(downloadUrl));
            }
            string endpoint = Routes.CorePlugins + "/install_from_url";
            string route = endpoint + "?plugin_download_url=" + Uri.EscapeDataString(downloadUrl.Trim());
            if (force)
            {
                route += "&force=true";
            }
            using HttpResponseMessage response = await SendHttpRequestAsync(HttpMethod.Post, route,
                cancellationToken: cancellationToken).ConfigureAwait(false);
            return await ReadInstalledPluginAsync(response, endpoint).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public Task<PluginManifest> InstallMarketplacePluginAsync(string pluginId, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            if (string.IsNullOrWhiteSpace(pluginId))
            {
                throw new ArgumentException("A plugin identifier is required.", nameof(pluginId));
            }
            return SendRequestAsync<PluginManifest>(HttpMethod.Post, Routes.CorePlugins + "/marketplace",
                new { id = pluginId.Trim() }, cancellationToken);
        }

        /// <inheritdoc />
        public Task RemovePluginAsync(string pluginId, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            return SendRequestAsync(HttpMethod.Delete, InstalledPluginRoute(pluginId), cancellationToken: cancellationToken);
        }

        /// <inheritdoc />
        public Task EnablePluginAsync(string pluginId, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            return SendRequestAsync(HttpMethod.Post, InstalledPluginRoute(pluginId) + "/enable", cancellationToken: cancellationToken);
        }

        /// <inheritdoc />
        public Task DisablePluginAsync(string pluginId, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            return SendRequestAsync(HttpMethod.Post, InstalledPluginRoute(pluginId) + "/disable", cancellationToken: cancellationToken);
        }

        /// <inheritdoc />
        public Task ReattachPluginAsync(PluginManifest manifest, string socketPath, int processId, int protocolVersion,
            string protocol = "grpc", CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            if (manifest is null)
            {
                throw new ArgumentNullException(nameof(manifest));
            }
            if (string.IsNullOrWhiteSpace(socketPath) || !socketPath.StartsWith("/", StringComparison.Ordinal))
            {
                throw new ArgumentException("An absolute plugin Unix socket path is required.", nameof(socketPath));
            }
            if (processId < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(processId));
            }
            if (protocolVersion < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(protocolVersion));
            }
            if (string.IsNullOrWhiteSpace(protocol))
            {
                throw new ArgumentException("The plugin protocol is required.", nameof(protocol));
            }
            JsonElement payload = JsonSerializer.SerializeToElement(new
            {
                Manifest = manifest,
                PluginReattachConfig = new
                {
                    Protocol = protocol,
                    ProtocolVersion = protocolVersion,
                    Addr = new { Name = socketPath, Net = "unix" },
                    Pid = processId
                }
            });
            return SendLocalPluginCommandAsync(Routes.CorePlugins + "/reattach", payload, cancellationToken);
        }

        /// <inheritdoc />
        public Task DetachPluginAsync(string pluginId, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            return SendLocalPluginCommandAsync(InstalledPluginRoute(pluginId) + "/detach", null, cancellationToken);
        }

        private static string InstalledPluginRoute(string pluginId)
        {
            return Routes.CorePlugins + "/" + EscapeReadIdentifier(pluginId, nameof(pluginId));
        }

        private async Task<PluginManifest> ReadInstalledPluginAsync(HttpResponseMessage response, string route)
        {
            string json = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                throw CreateRequestException(response, json, HttpMethod.Post, route);
            }
            return JsonSerializer.Deserialize<PluginManifest>(json) ?? throw new JsonException("The plugin manifest is missing.");
        }

        private async Task SendLocalPluginCommandAsync(string route, object? payload, CancellationToken cancellationToken)
        {
            using HttpResponseMessage response = await SendHttpRequestAsync(HttpMethod.Post, route, payload,
                requiresAuthorization: false, cancellationToken: cancellationToken).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                string json = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                throw CreateRequestException(response, json, HttpMethod.Post, route);
            }
        }
    }
}
