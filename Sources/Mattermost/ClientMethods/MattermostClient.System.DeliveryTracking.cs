using Mattermost.Constants;
using Mattermost.Models;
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
        public Task<DeliveryTrackingConfig> GetDeliveryTrackingConfigAsync(CancellationToken cancellationToken = default)
        {
            return SendRequestAsync<DeliveryTrackingConfig>(HttpMethod.Get, Routes.DeliveryTrackingConfig,
                cancellationToken: cancellationToken);
        }

        /// <inheritdoc />
        public Task UpdateDeliveryTrackingConfigAsync(bool enable, bool enableForAllChannels,
            IReadOnlyCollection<string>? channelIds = null, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            if (!enableForAllChannels && (channelIds is null || channelIds.Count == 0))
            {
                throw new ArgumentException("At least one channel is required when tracking selected channels.", nameof(channelIds));
            }
            Dictionary<string, object> payload = new Dictionary<string, object>
            {
                [nameof(DeliveryTrackingConfig.Enable)] = enable,
                [nameof(DeliveryTrackingConfig.EnableForAllChannels)] = enableForAllChannels
            };
            if (channelIds is object)
            {
                payload.Add(nameof(DeliveryTrackingConfig.ChannelIds), channelIds);
            }
            return SendRequestAsync(HttpMethod.Put, Routes.DeliveryTrackingConfig,
                JsonSerializer.SerializeToElement(payload), cancellationToken);
        }
    }
}
