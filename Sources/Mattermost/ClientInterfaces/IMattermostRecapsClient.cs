using Mattermost.Models.Recaps;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Mattermost
{
    /// <summary>On-demand and scheduled recaps for the signed-in user.</summary>
    public interface IMattermostRecapsClient
    {
        /// <summary>Queue generation of a recap for the specified channels using an available agent.</summary>
        Task<Recap> CreateRecapAsync(string title, IReadOnlyCollection<string> channelIds, string agentId,
            CancellationToken cancellationToken = default);

        /// <summary>List a page of the signed-in user's recaps.</summary>
        Task<IReadOnlyList<Recap>> GetRecapsAsync(int page = 0, int perPage = 60, CancellationToken cancellationToken = default);

        /// <summary>Get one of the signed-in user's recaps and its current generation state.</summary>
        Task<Recap> GetRecapAsync(string recapId, CancellationToken cancellationToken = default);

        /// <summary>Get the signed-in user's current recap limits, daily usage, and cooldown.</summary>
        Task<RecapLimitStatus> GetRecapLimitStatusAsync(CancellationToken cancellationToken = default);

        /// <summary>Mark one of the signed-in user's recaps as read and return the updated recap.</summary>
        Task<Recap> MarkRecapAsReadAsync(string recapId, CancellationToken cancellationToken = default);

        /// <summary>Mark all completed or failed recaps as viewed and return the identifiers that changed.</summary>
        Task<IReadOnlyList<string>> MarkRecapsAsViewedAsync(CancellationToken cancellationToken = default);

        /// <summary>Queue regeneration of an existing recap and return its updated state.</summary>
        Task<Recap> RegenerateRecapAsync(string recapId, CancellationToken cancellationToken = default);

        /// <summary>Delete one of the signed-in user's recaps.</summary>
        Task DeleteRecapAsync(string recapId, CancellationToken cancellationToken = default);

        /// <summary>Create an active recap schedule. Mattermost computes its first run time.</summary>
        Task<ScheduledRecap> CreateScheduledRecapAsync(ScheduledRecapSettings settings, CancellationToken cancellationToken = default);

        /// <summary>List a page of the signed-in user's recap schedules.</summary>
        Task<IReadOnlyList<ScheduledRecap>> GetScheduledRecapsAsync(int page = 0, int perPage = 60,
            CancellationToken cancellationToken = default);

        /// <summary>Get one of the signed-in user's recap schedules.</summary>
        Task<ScheduledRecap> GetScheduledRecapAsync(string scheduledRecapId, CancellationToken cancellationToken = default);

        /// <summary>Replace the schedule settings without changing whether it is paused or active.</summary>
        Task<ScheduledRecap> UpdateScheduledRecapAsync(string scheduledRecapId, ScheduledRecapSettings settings,
            CancellationToken cancellationToken = default);

        /// <summary>Pause a schedule and return its updated state.</summary>
        Task<ScheduledRecap> PauseScheduledRecapAsync(string scheduledRecapId, CancellationToken cancellationToken = default);

        /// <summary>Resume a schedule and return its updated state.</summary>
        Task<ScheduledRecap> ResumeScheduledRecapAsync(string scheduledRecapId, CancellationToken cancellationToken = default);

        /// <summary>Delete a recap schedule.</summary>
        Task DeleteScheduledRecapAsync(string scheduledRecapId, CancellationToken cancellationToken = default);
    }
}
