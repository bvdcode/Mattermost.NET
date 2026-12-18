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
        public Task<CloudProductLimits> GetCloudLimitsAsync(CancellationToken cancellationToken = default)
        {
            return SendRequestAsync<CloudProductLimits>(HttpMethod.Get, Routes.Cloud + "/limits", cancellationToken: cancellationToken);
        }

        /// <inheritdoc />
        public Task<IReadOnlyList<CloudProduct>> GetCloudProductsAsync(bool includeLegacy = false, CancellationToken cancellationToken = default)
        {
            string route = Routes.Cloud + "/products";
            if (includeLegacy)
            {
                route += "?include_legacy=true";
            }
            return SendRequestAsync<IReadOnlyList<CloudProduct>>(HttpMethod.Get, route,
                cancellationToken: cancellationToken, nullResultFactory: () => Array.Empty<CloudProduct>());
        }

        /// <inheritdoc />
        public Task<CloudCustomer> GetCloudCustomerAsync(CancellationToken cancellationToken = default)
        {
            return SendRequestAsync<CloudCustomer>(HttpMethod.Get, Routes.Cloud + "/customer", cancellationToken: cancellationToken);
        }

        /// <inheritdoc />
        [Obsolete(ObsoleteMessages.RemovedIn12_2)]
        public Task<CloudCustomer> UpdateCloudCustomerAsync(CloudCustomerInfo customer, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            if (customer is null)
            {
                throw new ArgumentNullException(nameof(customer));
            }
            cancellationToken.ThrowIfCancellationRequested();
            JsonElement body = JsonSerializer.SerializeToElement<CloudCustomerInfo>(customer);
            return SendRequestAsync<CloudCustomer>(HttpMethod.Put, Routes.Cloud + "/customer", body, cancellationToken);
        }

        /// <inheritdoc />
        [Obsolete(ObsoleteMessages.RemovedIn12_2)]
        public Task<CloudCustomer> UpdateCloudCustomerAddressAsync(CloudAddress address, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            if (address is null)
            {
                throw new ArgumentNullException(nameof(address));
            }
            cancellationToken.ThrowIfCancellationRequested();
            return SendRequestAsync<CloudCustomer>(HttpMethod.Put, Routes.Cloud + "/customer/address",
                JsonSerializer.SerializeToElement(address), cancellationToken);
        }

        /// <inheritdoc />
        public Task<CloudSubscription> GetCloudSubscriptionAsync(CancellationToken cancellationToken = default)
        {
            return SendRequestAsync<CloudSubscription>(HttpMethod.Get, Routes.Cloud + "/subscription", cancellationToken: cancellationToken);
        }

        /// <inheritdoc />
        [Obsolete(ObsoleteMessages.RemovedIn12_2)]
        public Task<IReadOnlyList<CloudInvoice>> GetCloudInvoicesAsync(CancellationToken cancellationToken = default)
        {
            return SendRequestAsync<IReadOnlyList<CloudInvoice>>(HttpMethod.Get, Routes.Cloud + "/subscription/invoices",
                cancellationToken: cancellationToken, nullResultFactory: () => Array.Empty<CloudInvoice>());
        }

        /// <inheritdoc />
        [Obsolete(ObsoleteMessages.RemovedIn12_2)]
        public Task<byte[]> DownloadCloudInvoicePdfAsync(string invoiceId, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            string route = Routes.Cloud + "/subscription/invoices/" + EscapeReadIdentifier(invoiceId, nameof(invoiceId)) + "/pdf";
            return GetBinaryContentAsync(route, cancellationToken);
        }
    }
}
