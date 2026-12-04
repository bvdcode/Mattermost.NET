using Mattermost.Constants;
using Mattermost.Enums;
using Mattermost.Models.Recaps;
using System;
using System.Globalization;
using System.Net.Http;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Mattermost
{
    public partial class MattermostClient
    {
        /// <inheritdoc />
        public Task<ScheduledRecap> CreateScheduledRecapAsync(ScheduledRecapSettings settings, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            return SendRequestAsync<ScheduledRecap>(HttpMethod.Post, Routes.ScheduledRecaps,
                ScheduledRecapPayload(settings), cancellationToken);
        }

        /// <inheritdoc />
        public Task<IReadOnlyList<ScheduledRecap>> GetScheduledRecapsAsync(int page = 0, int perPage = 60,
            CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            return SendRequestAsync<IReadOnlyList<ScheduledRecap>>(HttpMethod.Get, Routes.ScheduledRecaps + RecapPageQuery(page, perPage),
                cancellationToken: cancellationToken, nullResultFactory: () => Array.Empty<ScheduledRecap>());
        }

        /// <inheritdoc />
        public Task<ScheduledRecap> GetScheduledRecapAsync(string scheduledRecapId, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            return SendRequestAsync<ScheduledRecap>(HttpMethod.Get, ScheduledRecapRoute(scheduledRecapId), cancellationToken: cancellationToken);
        }

        /// <inheritdoc />
        public Task<ScheduledRecap> UpdateScheduledRecapAsync(string scheduledRecapId, ScheduledRecapSettings settings,
            CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            return SendRequestAsync<ScheduledRecap>(HttpMethod.Put, ScheduledRecapRoute(scheduledRecapId),
                ScheduledRecapPayload(settings), cancellationToken);
        }

        /// <inheritdoc />
        public Task<ScheduledRecap> PauseScheduledRecapAsync(string scheduledRecapId, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            return SendRequestAsync<ScheduledRecap>(HttpMethod.Post, ScheduledRecapRoute(scheduledRecapId) + "/pause",
                cancellationToken: cancellationToken);
        }

        /// <inheritdoc />
        public Task<ScheduledRecap> ResumeScheduledRecapAsync(string scheduledRecapId, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            return SendRequestAsync<ScheduledRecap>(HttpMethod.Post, ScheduledRecapRoute(scheduledRecapId) + "/resume",
                cancellationToken: cancellationToken);
        }

        /// <inheritdoc />
        public Task DeleteScheduledRecapAsync(string scheduledRecapId, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            return SendRequestAsync(HttpMethod.Delete, ScheduledRecapRoute(scheduledRecapId), cancellationToken: cancellationToken);
        }

        private static string ScheduledRecapRoute(string scheduledRecapId)
        {
            return Routes.ScheduledRecaps + "/" + EscapeReadIdentifier(scheduledRecapId, nameof(scheduledRecapId));
        }

        private static ScheduledRecapSettings ScheduledRecapPayload(ScheduledRecapSettings settings)
        {
            if (settings is null)
            {
                throw new ArgumentNullException(nameof(settings));
            }
            ThrowIfWhiteSpace(settings.Title, nameof(settings.Title));
            ThrowIfWhiteSpace(settings.AgentId, nameof(settings.AgentId));
            ThrowIfWhiteSpace(settings.TimeZone, nameof(settings.TimeZone));
            if (settings.DaysOfWeek == 0 || (settings.DaysOfWeek & ~RecapScheduleDays.EveryDay) != 0)
            {
                throw new ArgumentOutOfRangeException(nameof(settings.DaysOfWeek));
            }
            if (!TimeSpan.TryParseExact(settings.TimeOfDay, @"hh\:mm", CultureInfo.InvariantCulture, out _))
            {
                throw new ArgumentException("The time of day must use 24-hour HH:mm format.", nameof(settings.TimeOfDay));
            }
            if (settings.TimePeriod != RecapTimePeriod.Last24Hours && settings.TimePeriod != RecapTimePeriod.LastWeek
                && settings.TimePeriod != RecapTimePeriod.SinceLastRead)
            {
                throw new ArgumentOutOfRangeException(nameof(settings.TimePeriod));
            }
            IReadOnlyCollection<string>? channelIds = settings.ChannelIds;
            switch (settings.ChannelMode)
            {
                case ScheduledRecapChannelMode.Specific:
                    if (channelIds is null || channelIds.Count == 0)
                    {
                        throw new ArgumentException("At least one channel is required in specific mode.", nameof(settings.ChannelIds));
                    }
                    break;
                case ScheduledRecapChannelMode.AllUnreads:
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(settings.ChannelMode));
            }
            return new ScheduledRecapSettings
            {
                Title = settings.Title,
                DaysOfWeek = settings.DaysOfWeek,
                TimeOfDay = settings.TimeOfDay,
                TimeZone = settings.TimeZone.Trim(),
                TimePeriod = settings.TimePeriod,
                ChannelMode = settings.ChannelMode,
                ChannelIds = channelIds is null ? null : CopyRecapChannelIds(channelIds),
                CustomInstructions = settings.CustomInstructions,
                AgentId = settings.AgentId.Trim(),
                IsRecurring = settings.IsRecurring
            };
        }
    }
}
