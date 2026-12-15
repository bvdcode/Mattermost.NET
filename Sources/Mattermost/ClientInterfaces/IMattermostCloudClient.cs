using Mattermost.Constants;
using Mattermost.Models.Cloud;
using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Mattermost
{
    /// <summary>Mattermost Cloud workspace, billing and Customer Web Server operations.</summary>
    public interface IMattermostCloudClient
    {
        /// <summary>Check whether Mattermost can reach CWS. Does not use a user session.</summary>
        /// <returns>True when native status is available; false when it is unavailable.</returns>
        Task<bool> CheckCwsConnectionAsync(CancellationToken cancellationToken = default);

        /// <summary>Check whether hosted signup is available for a self-hosted workspace.</summary>
        /// <remarks>Requires authentication. The server returns a native error when signup is unavailable.</remarks>
        [Obsolete(ObsoleteMessages.RemovedIn12_2)]
        Task CheckHostedCustomerSignupAsync(CancellationToken cancellationToken = default);

        /// <summary>Ask CWS whether an email address is an eligible business address.</summary>
        /// <remarks>Requires authentication and an available CWS service. The address is sent to CWS. Native HTTP errors are not converted to a boolean.</remarks>
        /// <exception cref="JsonException">Mattermost returned a malformed response rather than a validation result.</exception>
        Task<bool> ValidateCloudBusinessEmailAsync(string email, CancellationToken cancellationToken = default);

        /// <summary>Ask CWS to validate the current Cloud workspace's business email.</summary>
        /// <remarks>Requires a Cloud workspace and billing write permission. Native HTTP errors are not converted to a boolean.</remarks>
        Task<bool> ValidateCloudWorkspaceBusinessEmailAsync(CancellationToken cancellationToken = default);

        /// <summary>Read Cloud Preview modal data. Requires authentication and a configured preview content bucket.</summary>
        Task<IReadOnlyList<CloudPreviewModal>> GetCloudPreviewModalDataAsync(CancellationToken cancellationToken = default);

        /// <summary>Read Cloud installation information. Requires IP filter read permission and a configured Cloud service.</summary>
        Task<CloudInstallation> GetCloudInstallationAsync(CancellationToken cancellationToken = default);

        /// <summary>Get workspace resource limits. Requires an eligible Mattermost Cloud workspace.</summary>
        Task<CloudProductLimits> GetCloudLimitsAsync(CancellationToken cancellationToken = default);

        /// <summary>List available Cloud products. The server restricts pricing metadata based on billing permissions.</summary>
        Task<IReadOnlyList<CloudProduct>> GetCloudProductsAsync(bool includeLegacy = false, CancellationToken cancellationToken = default);

        /// <summary>Read the Cloud customer record. Requires billing read permission.</summary>
        Task<CloudCustomer> GetCloudCustomerAsync(CancellationToken cancellationToken = default);

        /// <summary>Update editable Cloud customer details. Requires billing write permission.</summary>
        [Obsolete(ObsoleteMessages.RemovedIn12_2)]
        Task<CloudCustomer> UpdateCloudCustomerAsync(CloudCustomerInfo customer, CancellationToken cancellationToken = default);

        /// <summary>Update the Cloud customer's billing address. Requires billing write permission.</summary>
        [Obsolete(ObsoleteMessages.RemovedIn12_2)]
        Task<CloudCustomer> UpdateCloudCustomerAddressAsync(CloudAddress address, CancellationToken cancellationToken = default);

        /// <summary>Read the workspace's Cloud subscription. The server limits detail based on billing permissions.</summary>
        Task<CloudSubscription> GetCloudSubscriptionAsync(CancellationToken cancellationToken = default);

        /// <summary>List the Cloud subscription's invoices. Requires billing read permission.</summary>
        [Obsolete(ObsoleteMessages.RemovedIn12_2)]
        Task<IReadOnlyList<CloudInvoice>> GetCloudInvoicesAsync(CancellationToken cancellationToken = default);

        /// <summary>Download a Cloud subscription invoice as PDF. Requires billing read permission.</summary>
        [Obsolete(ObsoleteMessages.RemovedIn12_2)]
        Task<byte[]> DownloadCloudInvoicePdfAsync(string invoiceId, CancellationToken cancellationToken = default);

        /// <summary>Send a native CWS webhook using an explicitly supplied Cloud token issued for the destination.</summary>
        /// <remarks>Only for authorized CWS integrations. Does not use a user session, store cookies, or follow redirects.</remarks>
        Task PostCwsWebhookAsync(string cloudToken, JsonElement payload, CancellationToken cancellationToken = default);
    }
}
