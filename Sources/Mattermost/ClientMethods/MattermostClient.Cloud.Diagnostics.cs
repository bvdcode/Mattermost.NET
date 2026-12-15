using Mattermost.Constants;
using Mattermost.Models.Cloud;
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
        /// <inheritdoc />
        public async Task<bool> CheckCwsConnectionAsync(CancellationToken cancellationToken = default)
        {
            JsonElement body = await SendRequestAsync<JsonElement>(HttpMethod.Get, Routes.Cloud + "/check-cws-connection",
                cancellationToken: cancellationToken, requiresAuthorization: false).ConfigureAwait(false);
            if (body.ValueKind != JsonValueKind.Object || !body.TryGetProperty("status", out JsonElement status)
                || status.ValueKind != JsonValueKind.String)
            {
                throw new JsonException("Mattermost returned no CWS connection status.");
            }
            switch (status.GetString())
            {
                case "available": return true;
                case "unavailable": return false;
                default: throw new JsonException("Mattermost returned an unknown CWS connection status.");
            }
        }

        /// <inheritdoc />
        [Obsolete(ObsoleteMessages.RemovedIn12_2)]
        public Task CheckHostedCustomerSignupAsync(CancellationToken cancellationToken = default)
        {
            return SendRequestAsync(HttpMethod.Get, Routes.HostedCustomer + "/signup_available", cancellationToken: cancellationToken);
        }

        /// <inheritdoc />
        public Task<bool> ValidateCloudBusinessEmailAsync(string email, CancellationToken cancellationToken = default)
        {
            ThrowIfWhiteSpace(email, nameof(email));
            return ValidateCloudEmailAsync(Routes.Cloud + "/validate-business-email", new { email = email.Trim() }, cancellationToken);
        }

        /// <inheritdoc />
        public Task<bool> ValidateCloudWorkspaceBusinessEmailAsync(CancellationToken cancellationToken = default)
        {
            return ValidateCloudEmailAsync(Routes.Cloud + "/validate-workspace-business-email", null, cancellationToken);
        }

        /// <inheritdoc />
        public Task<IReadOnlyList<CloudPreviewModal>> GetCloudPreviewModalDataAsync(CancellationToken cancellationToken = default)
        {
            return SendRequestAsync<IReadOnlyList<CloudPreviewModal>>(HttpMethod.Get, Routes.Cloud + "/preview/modal_data",
                cancellationToken: cancellationToken, nullResultFactory: () => Array.Empty<CloudPreviewModal>());
        }

        /// <inheritdoc />
        public Task<CloudInstallation> GetCloudInstallationAsync(CancellationToken cancellationToken = default)
        {
            return SendRequestAsync<CloudInstallation>(HttpMethod.Get, Routes.Cloud + "/installation", cancellationToken: cancellationToken);
        }

        private async Task<bool> ValidateCloudEmailAsync(string route, object? request, CancellationToken cancellationToken)
        {
            JsonElement body = await SendRequestAsync<JsonElement>(HttpMethod.Post, route, request, cancellationToken).ConfigureAwait(false);
            if (body.ValueKind != JsonValueKind.Object || !body.TryGetProperty("is_valid", out JsonElement valid)
                || (valid.ValueKind != JsonValueKind.True && valid.ValueKind != JsonValueKind.False))
            {
                throw new JsonException("Mattermost returned no business email validation result.");
            }
            return valid.GetBoolean();
        }
    }
}
