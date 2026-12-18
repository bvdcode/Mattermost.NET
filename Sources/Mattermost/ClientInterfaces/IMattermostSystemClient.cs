using Mattermost.Constants;
using Mattermost.Enums;
using Mattermost.Models;
using Mattermost.Models.Agents;
using Mattermost.Models.Compliance;
using Mattermost.Models.Health;
using Mattermost.Models.Jobs;
using Mattermost.Models.Ldap;
using Mattermost.Models.Licensing;
using Mattermost.Models.Notices;
using Mattermost.Models.Plugins;
using Mattermost.Models.Responses;
using Mattermost.Models.Roles;
using Mattermost.Models.Saml;
using Mattermost.Models.Schemes;
using Mattermost.Models.Users;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Mattermost
{
    /// <summary>
    /// Server health, client settings, administration, roles, jobs and plugin metadata.
    /// </summary>
    public interface IMattermostSystemClient
    {
        /// <summary>Get status information for the nodes in the server's high-availability cluster.</summary>
        Task<IReadOnlyList<ClusterNodeStatus>> GetClusterStatusAsync(CancellationToken cancellationToken = default);

        /// <summary>Download the server's support packet as a ZIP archive. Requires a supporting license and Manage System permission.</summary>
        Task<byte[]> DownloadSupportPacketAsync(bool includeServerLogs = true, IReadOnlyCollection<string>? pluginIds = null,
            CancellationToken cancellationToken = default);

        /// <summary>Run a database integrity check through the Mattermost Local Mode Unix socket.</summary>
        /// <remarks>Use a client connected to the Local Mode socket. No HTTP session is used. The check can temporarily slow down the server.</remarks>
        Task<IReadOnlyList<DatabaseIntegrityResult>> CheckDatabaseIntegrityAsync(CancellationToken cancellationToken = default);

        /// <summary>Copy configuration between Mattermost server-side storage locations through the Local Mode Unix socket.</summary>
        /// <remarks>Use a client connected to the Local Mode socket. Locations are file paths or database connection strings in the server's environment. The destination can be overwritten; the running server is not switched to it.</remarks>
        Task MigrateServerConfigAsync(string source, string destination, CancellationToken cancellationToken = default);

        /// <summary>Get the workspace's IP filters. Requires a supported Mattermost Cloud workspace and IP filter read permission.</summary>
        Task<IReadOnlyList<AllowedIpRange>> GetIpFiltersAsync(CancellationToken cancellationToken = default);

        /// <summary>Apply a complete set of workspace IP filters and return the saved set.</summary>
        /// <remarks>Requires a supported Mattermost Cloud workspace and IP filter write permission. Read the existing set before editing it.</remarks>
        Task<IReadOnlyList<AllowedIpRange>> ApplyIpFiltersAsync(IReadOnlyCollection<AllowedIpRange> ranges,
            CancellationToken cancellationToken = default);

        /// <summary>Get the caller's IP address as seen by a supported Mattermost Cloud workspace.</summary>
        Task<string> GetMyIpAddressAsync(CancellationToken cancellationToken = default);

        /// <summary>List the agents available to the signed-in user.</summary>
        Task<IReadOnlyList<MattermostAgent>> GetAgentsAsync(CancellationToken cancellationToken = default);

        /// <summary>Check whether the server can communicate with its agents bridge and read the reason if unavailable.</summary>
        Task<AgentBridgeStatus> GetAgentBridgeStatusAsync(CancellationToken cancellationToken = default);

        /// <summary>List the language-model services available to the signed-in user.</summary>
        Task<IReadOnlyList<AgentService>> GetAgentServicesAsync(CancellationToken cancellationToken = default);

        /// <summary>Read the end-to-end agent bridge fixture and recorded requests. Requires testing mode and Manage System permission.</summary>
        Task<AgentBridgeTestState> GetAgentBridgeTestStateAsync(CancellationToken cancellationToken = default);

        /// <summary>Replace the agent bridge with deterministic responses for an end-to-end test.</summary>
        /// <remarks>Use only on isolated test servers. The fixture affects all users. Requires testing mode and Manage System permission.</remarks>
        Task<AgentBridgeTestState> ConfigureAgentBridgeTestAsync(AgentBridgeTestConfiguration configuration,
            CancellationToken cancellationToken = default);

        /// <summary>Clear the agent bridge fixture and its recorded requests. Requires testing mode and Manage System permission.</summary>
        Task ResetAgentBridgeTestAsync(CancellationToken cancellationToken = default);

        /// <summary>Acknowledge a received push notification. Returns the native status or notification object, or null when Mattermost sends no body.</summary>
        Task<JsonElement?> AcknowledgePushNotificationAsync(PushNotificationAcknowledgement acknowledgement,
            CancellationToken cancellationToken = default);

        /// <summary>Report the outcome of a client-side ephemeral mode cleanup. Requires Enterprise Advanced.</summary>
        /// <param name="postsDeleted">Number of posts deleted. Required on success.</param>
        /// <param name="playbookRunsDeleted">Number of playbook runs deleted. Required on success.</param>
        /// <param name="cleanupAt">Completion time in Unix milliseconds, if known.</param>
        /// <param name="errorReason">Failure reason. Null reports success; an empty string reports failure without a description.</param>
        /// <param name="cancellationToken">Cancels authentication and the request.</param>
        Task ReportEphemeralCleanupAsync(long? postsDeleted = null, long? playbookRunsDeleted = null,
            long? cleanupAt = null, string? errorReason = null, CancellationToken cancellationToken = default);

        /// <summary>Report the outcome of a client-side offline purge. Requires Enterprise Advanced.</summary>
        /// <param name="offlineTimeMinutes">Time spent offline in minutes. Required on success.</param>
        /// <param name="purgeAt">Completion time in Unix milliseconds, if known.</param>
        /// <param name="errorReason">Failure reason. Null reports success; an empty string reports failure without a description.</param>
        /// <param name="cancellationToken">Cancels authentication and the request.</param>
        Task ReportEphemeralOfflinePurgeAsync(long? offlineTimeMinutes = null, long? purgeAt = null,
            string? errorReason = null, CancellationToken cancellationToken = default);

        /// <summary>Report the outcome of a client-side wipe after revocation. Does not require an active session. Requires Enterprise Advanced.</summary>
        /// <param name="signature">The unchanged signature received in the server's wipe notification.</param>
        /// <param name="wipeAt">Completion time in Unix milliseconds, if known.</param>
        /// <param name="errorReason">Failure reason. Null reports success; an empty string reports failure without a description.</param>
        /// <param name="cancellationToken">Cancels the request.</param>
        Task ReportEphemeralSessionWipeAsync(string signature, long? wipeAt = null,
            string? errorReason = null, CancellationToken cancellationToken = default);

        /// <summary>Get the post delivery audit logging configuration. Requires Enterprise Advanced and Manage System permission.</summary>
        Task<DeliveryTrackingConfig> GetDeliveryTrackingConfigAsync(CancellationToken cancellationToken = default);

        /// <summary>Update the post delivery audit logging configuration. Requires Enterprise Advanced and Manage System permission.</summary>
        /// <param name="enable">Whether to log post delivery.</param>
        /// <param name="enableForAllChannels">Whether to track all channels. If false, supply a non-empty channel list.</param>
        /// <param name="channelIds">Replacement channel list. Null preserves the existing list; an empty list clears it.</param>
        /// <param name="cancellationToken">Cancels authentication and the request.</param>
        Task UpdateDeliveryTrackingConfigAsync(bool enable, bool enableForAllChannels,
            IReadOnlyCollection<string>? channelIds = null, CancellationToken cancellationToken = default);

        /// <summary>Download the ZIP results of a completed downloadable compliance export job.</summary>
        Task<byte[]> DownloadJobResultsAsync(string jobId, CancellationToken cancellationToken = default);

        /// <summary>Download the server's SAML service provider metadata as XML bytes, without authentication.</summary>
        Task<byte[]> GetSamlMetadataAsync(CancellationToken cancellationToken = default);

        /// <summary>Ask Mattermost to read an identity provider's metadata from the given HTTP or HTTPS URL.</summary>
        Task<SamlIdentityProviderMetadata> GetSamlIdentityProviderMetadataAsync(string metadataUrl,
            CancellationToken cancellationToken = default);

        /// <summary>Read which SAML certificates and keys are configured on the server.</summary>
        Task<SamlCertificateStatus> GetSamlCertificateStatusAsync(CancellationToken cancellationToken = default);

        /// <summary>Upload the service provider's public certificate.</summary>
        Task SetSamlPublicCertificateAsync(byte[] certificate, string fileName, CancellationToken cancellationToken = default);

        /// <summary>Upload the service provider's private key.</summary>
        Task SetSamlPrivateKeyAsync(byte[] privateKey, string fileName, CancellationToken cancellationToken = default);

        /// <summary>Upload the identity provider's public certificate.</summary>
        Task SetSamlIdentityProviderCertificateAsync(byte[] certificate, string fileName, CancellationToken cancellationToken = default);

        /// <summary>Remove the service provider's public certificate.</summary>
        Task DeleteSamlPublicCertificateAsync(CancellationToken cancellationToken = default);

        /// <summary>Remove the service provider's private key.</summary>
        Task DeleteSamlPrivateKeyAsync(CancellationToken cancellationToken = default);

        /// <summary>Remove the identity provider's public certificate.</summary>
        Task DeleteSamlIdentityProviderCertificateAsync(CancellationToken cancellationToken = default);

        /// <summary>Reset the selected SAML users' authentication data to their email addresses, or count them in a dry run.</summary>
        /// <param name="dryRun">If true, count users without changing their authentication data.</param>
        /// <param name="userIds">User IDs to restrict the operation to. Null selects all eligible SAML users; an empty list is invalid.</param>
        /// <param name="includeDeleted">Whether to include deleted users.</param>
        /// <param name="cancellationToken">Cancels authentication and the request.</param>
        /// <returns>The number of affected users, or the number that would be affected in a dry run.</returns>
        Task<int> ResetSamlAuthDataToEmailAsync(bool dryRun, IReadOnlyCollection<string>? userIds = null, bool includeDeleted = false,
            CancellationToken cancellationToken = default);

        /// <summary>Start synchronization using the server's current LDAP configuration.</summary>
        Task SyncLdapAsync(CancellationToken cancellationToken = default);

        /// <summary>Test the server's saved LDAP configuration.</summary>
        Task TestLdapConfigurationAsync(CancellationToken cancellationToken = default);

        /// <summary>Test an LDAP connection without saving configuration. Supply only the native LdapSettings object.</summary>
        Task TestLdapConnectionAsync(JsonElement settings, CancellationToken cancellationToken = default);

        /// <summary>Run a diagnostic without saving configuration. Supply only the native LdapSettings object.</summary>
        Task<IList<LdapDiagnosticResult>> TestLdapDiagnosticsAsync(LdapDiagnosticTest test, JsonElement settings,
            CancellationToken cancellationToken = default);

        /// <summary>Migrate the LDAP user identifier to the specified directory attribute.</summary>
        Task MigrateLdapIdAsync(string toAttribute, CancellationToken cancellationToken = default);

        /// <summary>Upload the public certificate used by the server's LDAP connection.</summary>
        Task SetLdapPublicCertificateAsync(byte[] certificate, string fileName, CancellationToken cancellationToken = default);

        /// <summary>Upload the private key used by the server's LDAP connection.</summary>
        Task SetLdapPrivateKeyAsync(byte[] privateKey, string fileName, CancellationToken cancellationToken = default);

        /// <summary>Remove the public certificate used by the server's LDAP connection.</summary>
        Task DeleteLdapPublicCertificateAsync(CancellationToken cancellationToken = default);

        /// <summary>Remove the private key used by the server's LDAP connection.</summary>
        Task DeleteLdapPrivateKeyAsync(CancellationToken cancellationToken = default);

        /// <summary>Read Health Dashboard findings from the last evaluation. Requires Mattermost 12.1 or later, the feature flag, an Enterprise license and manage_system.</summary>
        Task<HealthFindingList> GetHealthFindingsAsync(HealthFindingMuteFilter muted = HealthFindingMuteFilter.Unmuted,
            CancellationToken cancellationToken = default);

        /// <summary>Mute the health finding identified by its 32-character fingerprint.</summary>
        Task MuteHealthFindingAsync(string fingerprint, CancellationToken cancellationToken = default);

        /// <summary>Unmute the health finding identified by its 32-character fingerprint.</summary>
        Task UnmuteHealthFindingAsync(string fingerprint, CancellationToken cancellationToken = default);

        /// <summary>Create an ad hoc compliance report. Timestamps are Unix milliseconds. Requires the corresponding permission and server license.</summary>
        Task<ComplianceReport> CreateComplianceReportAsync(string description, long startAt, long endAt,
            string? keywords = null, string? emails = null, CancellationToken cancellationToken = default);

        /// <summary>Get a page of compliance reports.</summary>
        Task<IList<ComplianceReport>> GetComplianceReportsAsync(int page = 0, int perPage = 60, CancellationToken cancellationToken = default);

        /// <summary>Get a compliance report's metadata and current status.</summary>
        Task<ComplianceReport> GetComplianceReportAsync(string reportId, CancellationToken cancellationToken = default);

        /// <summary>Download the completed compliance report as ZIP archive bytes.</summary>
        Task<byte[]> DownloadComplianceReportAsync(string reportId, CancellationToken cancellationToken = default);

        /// <summary>Get a page of permission schemes. Requires Mattermost 5.0 or later.</summary>
        /// <param name="page">Zero-based page.</param>
        /// <param name="perPage">Positive page size.</param>
        /// <param name="scope">Optional team or channel scope filter.</param>
        /// <param name="cancellationToken">Cancels authentication and the request.</param>
        /// <remarks>Requires sysconsole_read_user_management_permissions. Does not retrieve every page automatically.</remarks>
        Task<IList<Scheme>> GetSchemesAsync(int page = 0, int perPage = 60, SchemeScope? scope = null, CancellationToken cancellationToken = default);

        /// <summary>Get a permission scheme. Requires sysconsole_read_user_management_permissions.</summary>
        Task<Scheme> GetSchemeAsync(string schemeId, CancellationToken cancellationToken = default);

        /// <summary>Create a team or channel permission scheme with server-created default roles.</summary>
        /// <param name="displayName">Nonblank display name.</param>
        /// <param name="scope">Team or channel scope.</param>
        /// <param name="name">Optional unique name; null lets the server generate it.</param>
        /// <param name="description">Description, trimmed before sending.</param>
        /// <param name="cancellationToken">Cancels authentication and the request, not a creation already applied.</param>
        /// <remarks>Requires sysconsole_write_user_management_permissions and a license supporting custom permission schemes. Does not assign the scheme to resources.</remarks>
        Task<Scheme> CreateSchemeAsync(string displayName, SchemeScope scope, string? name = null, string description = "", CancellationToken cancellationToken = default);

        /// <summary>Change selected permission scheme metadata. Null leaves a field unchanged; empty description clears it.</summary>
        /// <remarks>Requires sysconsole_write_user_management_permissions and a supporting license. Scope and default roles are not changed; server name validation remains enforced.</remarks>
        Task<Scheme> PatchSchemeAsync(string schemeId, string? name = null, string? displayName = null, string? description = null, CancellationToken cancellationToken = default);

        /// <summary>Soft-delete a permission scheme and its associated roles.</summary>
        /// <remarks>Requires sysconsole_write_user_management_permissions and a supporting license. Resources using the scheme revert to their applicable defaults.</remarks>
        Task DeleteSchemeAsync(string schemeId, CancellationToken cancellationToken = default);

        /// <summary>Get a page of teams using a team-scoped scheme. Requires sysconsole_read_user_management_teams.</summary>
        Task<IList<Mattermost.Models.Teams.Team>> GetSchemeTeamsAsync(string schemeId, int page = 0, int perPage = 60, CancellationToken cancellationToken = default);

        /// <summary>Get a page of channels using a channel-scoped scheme. Requires sysconsole_read_user_management_channels.</summary>
        Task<IList<Mattermost.Models.Channels.Channel>> GetSchemeChannelsAsync(string schemeId, int page = 0, int perPage = 60, CancellationToken cancellationToken = default);

        /// <summary>Replace the complete permission list of a role.</summary>
        /// <param name="roleId">Role identifier.</param>
        /// <param name="permissions">Complete permission names, trimmed and copied before authentication. Empty removes all permissions.</param>
        /// <param name="cancellationToken">Cancels authentication and the request, not permission changes already applied.</param>
        /// <remarks>Unprotected roles require sysconsole_write_user_management_permissions; protected system roles require manage_system instead. The server additionally checks sysconsole_write_user_management_permissions for its standard member/admin roles, or sysconsole_write_user_management_system_roles for other roles, including custom roles. Guest-role changes may require a license. The server validates permissions, removes duplicates and rejects protected permission changes. Read the role first to preserve other permissions. Does not merge or retry.</remarks>
        Task<Role> UpdateRolePermissionsAsync(string roleId, IEnumerable<string> permissions, CancellationToken cancellationToken = default);

        /// <summary>Send a notification test message from the system bot to the current user.</summary>
        /// <param name="cancellationToken">Cancels authentication and the request, not a message already created by the server.</param>
        /// <remarks>Requires authentication. Creates a direct channel with the system bot if needed and posts a message with native forced-notification behavior. Successful completion does not confirm delivery of email or push notifications to a device. Does not change notification settings or test another user's account.</remarks>
        Task SendTestNotificationAsync(CancellationToken cancellationToken = default);

        /// <summary>Get product notices selected for the current user in a team. Requires Mattermost 5.26 or later.</summary>
        /// <param name="teamId">Team identifier; surrounding whitespace is trimmed.</param>
        /// <param name="client">Web, desktop, iOS or Android client platform.</param>
        /// <param name="clientVersion">Nonblank client version, trimmed and passed to native notice filtering.</param>
        /// <param name="locale">Optional client locale. Null or blank omits the query parameter; the server determines the returned language.</param>
        /// <param name="cancellationToken">Cancels authentication and the request.</param>
        /// <returns>The server-selected list, which can be empty when no notice applies or notices are disabled.</returns>
        /// <remarks>Requires authentication. Server settings, user roles, client and server versions, notice conditions and previous views determine eligibility. Does not mark notices viewed or change server settings.</remarks>
        Task<IList<ProductNotice>> GetProductNoticesAsync(string teamId, ProductNoticeClientType client,
            string clientVersion, string? locale = null, CancellationToken cancellationToken = default);

        /// <summary>Mark selected product notices viewed by the current user. Requires Mattermost 5.26 or later.</summary>
        /// <param name="noticeIds">Nonempty collection of nonblank notice identifiers, trimmed and copied before authentication.</param>
        /// <param name="cancellationToken">Cancels authentication and the request, not a view already recorded by the server.</param>
        /// <remarks>Requires authentication. Updates the current user's view counts and timestamps across teams, not notice content or other users. The server deduplicates identifiers. Repeatable notices may return later according to server policy; cancellation cannot undo recorded views.</remarks>
        Task MarkProductNoticesViewedAsync(IEnumerable<string> noticeIds, CancellationToken cancellationToken = default);

        /// <summary>Ask the server for a URL's first redirect location.</summary>
        /// <param name="url">Absolute HTTP or HTTPS URL. Surrounding whitespace is trimmed.</param>
        /// <param name="cancellationToken">Cancels authentication and the request.</param>
        /// <returns>The server's Location header, which may be relative, or an empty string when no location is available.</returns>
        /// <remarks>Requires authentication. The server makes a HEAD request without following redirects and applies its outbound-request restrictions and cache. Returns an empty string when link previews are disabled, the target cannot be reached, no Location header exists or the header exceeds the server limit. Does not fetch the target from this client or resolve a redirect chain.</remarks>
        Task<string> GetRedirectLocationAsync(string url, CancellationToken cancellationToken = default);

        /// <summary>Mark the server as busy, temporarily disabling non-critical services. Requires Mattermost 5.20 or later.</summary>
        /// <param name="seconds">Duration from 1 through 86400 seconds. Defaults to 3600; replaces the current busy expiry.</param>
        /// <param name="cancellationToken">Cancels authentication and the request, not a busy flag already set by the server.</param>
        /// <remarks>Requires manage_system. Affects server services such as search, presence and typing notifications. The server automatically expires the flag; this method neither waits for expiry nor clears it when canceled. Use GetServerBusyAsync to read the actual state.</remarks>
        Task SetServerBusyAsync(int seconds = MattermostApiLimits.DefaultServerBusySeconds,
            CancellationToken cancellationToken = default);

        /// <summary>Clear the server busy flag and re-enable non-critical services. Requires Mattermost 5.20 or later.</summary>
        /// <param name="cancellationToken">Cancels authentication and the request.</param>
        /// <remarks>Requires manage_system. Clears the current server-wide flag, including one set by another administrator. An already idle server remains idle.</remarks>
        Task ClearServerBusyAsync(CancellationToken cancellationToken = default);

        /// <summary>Download the current server log file as bytes.</summary>
        /// <param name="cancellationToken">Cancels authentication and the request.</param>
        /// <remarks>Requires get_logs; restricted administrators are rejected. Downloads the configured current log file, not a paged query or support archive. Server-side file logging must provide an accessible file. The complete response is buffered in memory and can contain sensitive server data.</remarks>
        Task<byte[]> DownloadServerLogsAsync(CancellationToken cancellationToken = default);

        /// <summary>Expand system-console subsection permissions with their native ancillary permissions. Requires Mattermost 9.10 or later.</summary>
        /// <param name="subsectionPermissions">Nonempty collection of nonblank permission names. Names are trimmed and copied before authentication.</param>
        /// <param name="cancellationToken">Cancels authentication and the request.</param>
        /// <returns>The server's permission-name list, including requested permissions and their dependencies. Order is not guaranteed by the server.</returns>
        /// <remarks>Requires authentication, not an administrator role. Calculates permission dependencies; does not grant permissions, update roles or report the current user's effective access.</remarks>
        Task<IList<string>> GetAncillaryPermissionsAsync(IEnumerable<string> subsectionPermissions,
            CancellationToken cancellationToken = default);

        /// <summary>Reload the server configuration from its configured storage.</summary>
        /// <param name="cancellationToken">Cancels authentication and the request, not a reload already accepted by the server.</param>
        /// <remarks>Requires reload_config; restricted administrators are rejected. Reads the server's configuration storage, not a local client file; externally changed persisted settings can take effect.</remarks>
        Task ReloadServerConfigAsync(CancellationToken cancellationToken = default);

        /// <summary>Invalidate the server's in-memory caches.</summary>
        /// <param name="cancellationToken">Cancels authentication and the request, not invalidation already accepted by the server.</param>
        /// <remarks>Requires invalidate_caches; restricted administrators are rejected. Applies to server caches, not this client's cached authentication. Performance can be reduced while caches are repopulated.</remarks>
        Task InvalidateServerCachesAsync(CancellationToken cancellationToken = default);

        /// <summary>Recycle the server's database connection pools.</summary>
        /// <param name="cancellationToken">Cancels authentication and the request, not recycling already accepted by the server.</param>
        /// <remarks>Requires recycle_database_connections; restricted administrators are rejected. The server can hold the request during recycling; in-use connections may remain until released. Does not restart the database server or migrate data.</remarks>
        Task RecycleDatabaseConnectionsAsync(CancellationToken cancellationToken = default);

        /// <summary>Create a server background job. Requires Mattermost 4.1 or later.</summary>
        /// <param name="jobType">Native job type. The server validates support, permissions and worker availability.</param>
        /// <param name="data">Optional job-specific string map, copied before authentication. Keys and values are preserved; values cannot be null.</param>
        /// <param name="cancellationToken">Cancels authentication and the request, not a job that has already been created.</param>
        /// <remarks>Creation permission depends on the job type. Sends only type and data; the server assigns identity, time and status. Jobs can change server data as soon as a worker claims them. This method does not wait for completion.</remarks>
        Task<Job> CreateJobAsync(string jobType, IDictionary<string, string>? data = null, CancellationToken cancellationToken = default);

        /// <summary>Request cancellation of a background job. Requires Mattermost 4.1 or later.</summary>
        /// <param name="jobId">Job identifier.</param>
        /// <param name="cancellationToken">Cancels authentication and the request.</param>
        /// <remarks>Requires permission to create the job's type. Pending jobs become canceled immediately; running jobs receive a cancellation request. The server rejects already terminal jobs. Does not wait for worker shutdown or undo completed work.</remarks>
        Task CancelJobAsync(string jobId, CancellationToken cancellationToken = default);

        /// <summary>Update a background job's management status.</summary>
        /// <param name="jobId">Job identifier.</param>
        /// <param name="status">Pending, CancelRequested or Canceled; other statuses are not writable through this endpoint.</param>
        /// <param name="force">Bypass native transition checks, not permission checks. Can requeue or cancel jobs unexpectedly.</param>
        /// <param name="cancellationToken">Cancels authentication and the request.</param>
        /// <remarks>Requires permission to manage the job's type. Native transitions are checked by default. CancelRequested cancels a pending job immediately rather than persisting that intermediate status. Does not wait for workers or undo completed work.</remarks>
        Task UpdateJobStatusAsync(string jobId, JobStatusUpdate status, bool force = false, CancellationToken cancellationToken = default);

        /// <summary>List available files in the server's export directory. Requires Mattermost 5.33 or later.</summary>
        /// <param name="cancellationToken">Cancels authentication and the request.</param>
        /// <returns>Exact filenames without paths. The list can be empty.</returns>
        /// <remarks>Requires a system administrator. Does not create an export or wait for an export job to finish.</remarks>
        Task<IList<string>> GetExportsAsync(CancellationToken cancellationToken = default);

        /// <summary>Download an export archive. Requires Mattermost 5.33 or later.</summary>
        /// <param name="exportName">Exact filename returned by GetExportsAsync. Paths and control characters are rejected; the name is not trimmed.</param>
        /// <param name="cancellationToken">Cancels authentication and the request.</param>
        /// <returns>The complete archive buffered in memory.</returns>
        /// <remarks>Requires a system administrator. Export archives can contain sensitive workspace data and be large. An absent file produces the native HTTP 404 error.</remarks>
        Task<byte[]> DownloadExportAsync(string exportName, CancellationToken cancellationToken = default);

        /// <summary>Create a temporary signed download URL for a server export.</summary>
        /// <remarks>Requires a Mattermost Cloud server, a dedicated export store capable of signing links, and system administrator access. The client does not follow the URL.</remarks>
        Task<PresignedExportUrl> CreatePresignedExportUrlAsync(string exportName, CancellationToken cancellationToken = default);

        /// <summary>Delete an export file. Requires Mattermost 5.33 or later.</summary>
        /// <param name="exportName">Exact filename returned by GetExportsAsync. Paths and control characters are rejected; the name is not trimmed.</param>
        /// <param name="cancellationToken">Cancels authentication and the request, not a deletion already applied.</param>
        /// <remarks>Requires a system administrator. Deletes the server-side file, not the export job or workspace data. Deleting an absent file succeeds.</remarks>
        Task DeleteExportAsync(string exportName, CancellationToken cancellationToken = default);

        /// <summary>List completed files in the server's import directory. Requires Mattermost 5.31 or later.</summary>
        /// <param name="cancellationToken">Cancels authentication and the request.</param>
        /// <remarks>Requires a system administrator. Returns filenames without paths; unfinished upload files are excluded. Listing does not process an import.</remarks>
        Task<IList<string>> GetImportsAsync(CancellationToken cancellationToken = default);

        /// <summary>Delete an import archive. Requires Mattermost 5.31 or later.</summary>
        /// <param name="importName">Exact filename from GetImportsAsync, ending in lowercase .zip. Paths and control characters are rejected; the name is not trimmed.</param>
        /// <param name="cancellationToken">Cancels authentication and the request.</param>
        /// <remarks>Requires manage_system. The native delete route accepts only .zip names. Deleting an absent archive succeeds; this operation removes a file, not an import-processing job or imported data.</remarks>
        Task DeleteImportAsync(string importName, CancellationToken cancellationToken = default);

        /// <summary>Check whether the server supports an in-place upgrade to Enterprise Edition.</summary>
        /// <param name="cancellationToken">Cancels authentication and the request.</param>
        /// <remarks>Requires manage_system. Completes when eligible; permission and platform failures remain native HTTP errors, not a false result. This read does not start an upgrade, download binaries or restart the server.</remarks>
        Task CheckEnterpriseUpgradeAllowedAsync(CancellationToken cancellationToken = default);

        /// <summary>Read in-place Enterprise Edition upgrade progress. Requires Mattermost 5.27 or later.</summary>
        /// <param name="cancellationToken">Cancels authentication and the request.</param>
        /// <remarks>Requires manage_system. The server may report an upgrade error inside an HTTP 200 response; inspect Error. This read does not start an upgrade or restart the server.</remarks>
        Task<EnterpriseUpgradeStatus> GetEnterpriseUpgradeStatusAsync(CancellationToken cancellationToken = default);

        /// <summary>Start an in-place upgrade from Team Edition to Enterprise Edition. Requires manage_system.</summary>
        /// <remarks>Successful completion means the server queued the upgrade. Use GetEnterpriseUpgradeStatusAsync to monitor it before requesting a restart.</remarks>
        Task StartEnterpriseUpgradeAsync(CancellationToken cancellationToken = default);

        /// <summary>Read server-reported seat and post-history limits.</summary>
        /// <param name="cancellationToken">Cancels authentication and the request.</param>
        /// <remarks>Requires authentication. User/guest limits and counts require both system administrator status and sysconsole_read_user_management_users; otherwise those fields are zero, while history fields remain available.</remarks>
        Task<ServerLimits> GetServerLimitsAsync(CancellationToken cancellationToken = default);

        /// <summary>Read the server's approximate user-post count. Requires Mattermost 7.0 or later.</summary>
        /// <param name="cancellationToken">Cancels authentication and the request.</param>
        /// <returns>Server-rounded 64-bit count, excluding deleted posts and system messages. Not an exact post count.</returns>
        /// <remarks>Requires authentication. The server may cache and round the count; no client-side recount is performed.</remarks>
        [Obsolete(ObsoleteMessages.RemovedIn12_2)]
        Task<long> GetPostsUsageAsync(CancellationToken cancellationToken = default);

        /// <summary>Read approximate file-storage usage in bytes. Requires Mattermost 7.1 or later.</summary>
        /// <param name="cancellationToken">Cancels authentication and the request.</param>
        /// <returns>Server-rounded 64-bit byte count, not an exact storage inventory.</returns>
        /// <remarks>Requires authentication. Returns the native aggregate, without downloading or scanning files.</remarks>
        [Obsolete(ObsoleteMessages.RemovedIn12_2)]
        Task<long> GetStorageUsageAsync(CancellationToken cancellationToken = default);

        /// <summary>Read active-team and cloud-archived-team counts.</summary>
        /// <param name="cancellationToken">Cancels authentication and the request.</param>
        /// <remarks>Requires authentication. CloudArchived counts teams explicitly archived by cloud limits, not all deleted teams.</remarks>
        [Obsolete(ObsoleteMessages.RemovedIn12_2)]
        Task<TeamsUsage> GetTeamsUsageAsync(CancellationToken cancellationToken = default);

        /// <summary>Patch selected server configuration fields. Requires Mattermost 5.20 or later.</summary>
        /// <param name="configuration">Native case-sensitive configuration section names mapped to JSON objects containing selected fields.</param>
        /// <param name="cancellationToken">Cancels authentication and the request; cannot undo applied settings.</param>
        /// <returns>Updated permission-filtered configuration, with sensitive values masked by the server.</returns>
        /// <remarks>Requires a system console write permission. Omitted fields are preserved; environment overrides and security restrictions still apply. Plugin maps are not recursively field-patched. Input JSON sections are copied before authentication.</remarks>
        Task<IDictionary<string, JsonElement>> PatchServerConfigAsync(IDictionary<string, JsonElement> configuration,
            CancellationToken cancellationToken = default);

        /// <summary>Replace the writable server configuration with a complete configuration snapshot.</summary>
        /// <param name="configuration">Native case-sensitive section names with JSON object values. Read the full current configuration without removing masked values or defaults before editing it.</param>
        /// <param name="cancellationToken">Cancels authentication and the request, not settings already applied by the server.</param>
        /// <returns>The server's permission-filtered configuration with sensitive values masked.</returns>
        /// <remarks>Requires a system console write permission. Unlike PatchServerConfigAsync, omitted writable settings receive server defaults. The SDK copies sections before authentication but does not read or merge existing settings. Native masked secret placeholders retain existing secrets; environment overrides, protected settings and server validation still apply. Concurrent configuration edits can be overwritten.</remarks>
        Task<IDictionary<string, JsonElement>> UpdateServerConfigAsync(IDictionary<string, JsonElement> configuration,
            CancellationToken cancellationToken = default);

        /// <summary>Ask the server to test a Site URL with a Mattermost ping request. Requires Mattermost 5.16 or later.</summary>
        /// <param name="siteUrl">Absolute HTTP or HTTPS URL; surrounding whitespace is removed.</param>
        /// <param name="cancellationToken">Cancels authentication and the request.</param>
        /// <remarks>Requires test_site_url and disallows restricted administrators. Does not change the configured Site URL.</remarks>
        Task TestSiteUrlAsync(string siteUrl, CancellationToken cancellationToken = default);

        /// <summary>Test connectivity and read/write access to the server's current file storage backend. Requires Mattermost 11.10 or later.</summary>
        /// <param name="cancellationToken">Cancels authentication and the request.</param>
        /// <remarks>Requires test_s3. Supports local, S3 and Azure storage on supporting servers. Uses current configuration and performs temporary storage operations without saving settings.</remarks>
        Task TestFileStoreConnectionAsync(CancellationToken cancellationToken = default);

        /// <summary>Test storage through the legacy S3 endpoint without saving configuration.</summary>
        /// <remarks>Requires test_s3. Null configuration uses the current backend. A supplied configuration must contain the complete native FileSettings section. On recent servers the route also supports other backends; prefer TestFileStoreConnectionAsync for the current backend.</remarks>
        Task TestS3ConnectionAsync(IDictionary<string, JsonElement>? configuration = null,
            CancellationToken cancellationToken = default);

        /// <summary>Send a test email to the authenticated administrator without saving configuration.</summary>
        /// <remarks>Requires test_email and an unrestricted administrator session. Null configuration uses current settings; otherwise include the complete native EmailSettings section. Servers can validate the supplied draft but send through the active mail configuration.</remarks>
        Task SendTestEmailAsync(IDictionary<string, JsonElement>? configuration = null, CancellationToken cancellationToken = default);

        /// <summary>Test a server's Elasticsearch connection without saving configuration.</summary>
        /// <remarks>Requires test_elasticsearch and an unrestricted administrator session. Null uses current settings; otherwise include the complete native ElasticsearchSettings section.</remarks>
        Task TestElasticsearchAsync(IDictionary<string, JsonElement>? configuration = null, CancellationToken cancellationToken = default);

        /// <summary>Delete Elasticsearch indexes. An explicit null selects all; a nonempty collection selects only the named indexes.</summary>
        /// <remarks>Requires purge_elasticsearch_indexes and an unrestricted administrator session. An empty collection is rejected. This does not schedule a new indexing job.</remarks>
        Task PurgeElasticsearchIndexesAsync(IReadOnlyCollection<string>? indexes, CancellationToken cancellationToken = default);

        /// <summary>Request a server restart after an in-place upgrade to Enterprise Edition. Requires manage_system.</summary>
        /// <remarks>Mattermost only restarts once its upgrade reports completion. HTTP success means the request was accepted, not that the server restarted or is ready.</remarks>
        Task RestartServerAsync(CancellationToken cancellationToken = default);

        /// <summary>Submit a client message to the server log using an authenticated session.</summary>
        /// <param name="message">Message sent unchanged; the server may truncate it and adds a client-log prefix.</param>
        /// <param name="error">Request ERROR instead of DEBUG. Without manage_system, the server downgrades to DEBUG unless developer mode is enabled.</param>
        /// <param name="cancellationToken">Cancels authentication and the request.</param>
        /// <returns>The prefixed message returned by the server, not proof that the active log sink recorded it.</returns>
        Task<string> AddClientLogAsync(string message, bool error = false, CancellationToken cancellationToken = default);

        /// <summary>Query structured server logs grouped by node identifier.</summary>
        /// <param name="page">Zero-based page.</param>
        /// <param name="logsPerPage">Between one and MaxServerLogsPerPage entries per node.</param>
        /// <param name="serverNames">Optional native server-name filters; null or empty selects all nodes.</param>
        /// <param name="logLevels">Optional native case-sensitive level strings, such as "error"; null or empty selects all levels.</param>
        /// <param name="from">Optional inclusive lower date bound with an explicit offset.</param>
        /// <param name="to">Optional inclusive upper date bound with an explicit offset.</param>
        /// <param name="cancellationToken">Cancels authentication and the request.</param>
        /// <returns>Native JSON log objects; individual fields depend on the log producer. Empty results contain no nodes.</returns>
        /// <remarks>Requires get_logs and disallows restricted administrators. Dates use the native millisecond/offset layout. Server logging must be configured for entries to be available; logs can contain sensitive data.</remarks>
        Task<IDictionary<string, IList<JsonElement>>> QueryServerLogsAsync(int page = 0,
            int logsPerPage = MattermostApiLimits.MaxServerLogsPerPage, IEnumerable<string>? serverNames = null,
            IEnumerable<string>? logLevels = null, DateTimeOffset? from = null, DateTimeOffset? to = null,
            CancellationToken cancellationToken = default);

        /// <summary>Read the server configuration visible to the current account.</summary>
        /// <param name="removeMasked">Omit masked values. Requires Mattermost 10.4 or later.</param>
        /// <param name="removeDefaults">Omit default values. Requires Mattermost 10.4 or later.</param>
        /// <param name="cancellationToken">Cancels authentication and the request.</param>
        /// <returns>Native configuration sections, preserving field names and JSON value types.</returns>
        /// <remarks>Requires a system console read permission; the server filters sections by permission and masks secrets. Configuration may still contain sensitive data. Does not change settings.</remarks>
        Task<IDictionary<string, JsonElement>> GetServerConfigAsync(bool removeMasked = false, bool removeDefaults = false,
            CancellationToken cancellationToken = default);

        /// <summary>Read which configuration fields are overridden by environment variables. Requires Mattermost 4.10 or later.</summary>
        /// <param name="cancellationToken">Cancels authentication and the request.</param>
        /// <returns>Permission-filtered native sections containing override flags, not the environment variable values. An empty or null server result becomes an empty dictionary.</returns>
        Task<IDictionary<string, JsonElement>> GetEnvironmentConfigAsync(CancellationToken cancellationToken = default);

        /// <summary>Read the applied database schema migrations.</summary>
        /// <param name="cancellationToken">Cancels authentication and the request.</param>
        /// <remarks>Requires a system console read permission. Does not run migrations or modify the database.</remarks>
        Task<IList<AppliedSchemaMigration>> GetAppliedSchemaMigrationsAsync(CancellationToken cancellationToken = default);

        /// <summary>Read whether the first administrator has completed initial server setup.</summary>
        /// <param name="cancellationToken">Cancels authentication and the request.</param>
        /// <remarks>Requires manage_system. Does not complete setup or install plugins.</remarks>
        Task<bool> GetFirstAdminOnboardingCompleteAsync(CancellationToken cancellationToken = default);

        /// <summary>Complete the first administrator setup and optionally install Marketplace plugins. Requires manage_system.</summary>
        /// <remarks>Self-hosted Mattermost requires an organization name. Omit plugin IDs to complete setup without requesting plugin installation.</remarks>
        Task CompleteFirstAdminOnboardingAsync(string? organization = null, IReadOnlyCollection<string>? pluginIds = null,
            CancellationToken cancellationToken = default);

        /// <summary>Upload the certificate that Mattermost uses to verify TLS connections to its audit log service.</summary>
        /// <remarks>Requires sysconsole_write_experimental_features. Replaces the existing audit log certificate; this does not test the connection.</remarks>
        Task UploadAuditLogCertificateAsync(byte[] certificate, string fileName, CancellationToken cancellationToken = default);

        /// <summary>Remove the certificate used for audit log TLS verification. Requires sysconsole_write_experimental_features.</summary>
        Task DeleteAuditLogCertificateAsync(CancellationToken cancellationToken = default);

        /// <summary>Read information about the latest Mattermost server release.</summary>
        /// <param name="cancellationToken">Cancels authentication and the request.</param>
        /// <remarks>Requires manage_system and a non-restricted administrator session. The server fetches release metadata; this does not upgrade or restart the server.</remarks>
        Task<ServerRelease> GetLatestServerReleaseAsync(CancellationToken cancellationToken = default);

        /// <summary>Get a page of audit entries for all users.</summary>
        /// <param name="page">Zero-based page.</param>
        /// <param name="perPage">Positive page size.</param>
        /// <param name="cancellationToken">Cancels authentication and the request.</param>
        /// <remarks>Requires read_audits. Entries may include private addresses, session identifiers and event details.</remarks>
        Task<IList<UserAudit>> GetServerAuditsAsync(int page = 0, int perPage = 60, CancellationToken cancellationToken = default);

        /// <summary>Get a page of server log lines.</summary>
        /// <param name="page">Zero-based page.</param>
        /// <param name="logsPerPage">Between one and MaxServerLogsPerPage lines.</param>
        /// <param name="cancellationToken">Cancels authentication and the request.</param>
        /// <remarks>Requires get_logs and a non-restricted administrator session. Logs may contain sensitive data.</remarks>
        Task<IList<string>> GetServerLogsAsync(int page = 0, int logsPerPage = MattermostApiLimits.MaxServerLogsPerPage,
            CancellationToken cancellationToken = default);

        /// <summary>Get a server analytics report using the native name/value format. Requires Mattermost 4.0 or later.</summary>
        /// <param name="report">Report to retrieve.</param>
        /// <param name="teamId">Optional team filter; null requests server-wide data.</param>
        /// <param name="cancellationToken">Cancels authentication and the request.</param>
        /// <remarks>Requires get_analytics. Names and values depend on the requested report.</remarks>
        Task<IList<AnalyticsRow>> GetServerAnalyticsAsync(AnalyticsReport report = AnalyticsReport.Standard, string? teamId = null,
            CancellationToken cancellationToken = default);

        /// <summary>Read the server's busy flag and expiry. Requires Mattermost 5.20 or later.</summary>
        /// <param name="cancellationToken">Cancels authentication and the request.</param>
        /// <remarks>Requires manage_system. Does not set or clear the flag.</remarks>
        Task<ServerBusyState> GetServerBusyAsync(CancellationToken cancellationToken = default);

        /// <summary>Get a page of background jobs readable by the current session. Requires Mattermost 4.1 or later.</summary>
        /// <param name="page">Zero-based page.</param>
        /// <param name="perPage">Positive page size.</param>
        /// <param name="jobType">Optional native job type; null includes all readable types.</param>
        /// <param name="status">Optional native job status; null includes all statuses.</param>
        /// <param name="cancellationToken">Cancels authentication and the request.</param>
        /// <remarks>Permissions depend on job type. Does not accept a team filter.</remarks>
        Task<IList<Job>> GetJobsAsync(int page = 0, int perPage = 60, string? jobType = null, string? status = null,
            CancellationToken cancellationToken = default);

        /// <summary>Get a background job by identifier. Requires Mattermost 4.1 or later.</summary>
        /// <param name="jobId">Job identifier.</param>
        /// <param name="cancellationToken">Cancels authentication and the request.</param>
        /// <remarks>Requires permission to read the job's type.</remarks>
        Task<Job> GetJobAsync(string jobId, CancellationToken cancellationToken = default);

        /// <summary>Get a page of background jobs of one native type. Requires Mattermost 4.1 or later.</summary>
        /// <param name="jobType">Native job type.</param>
        /// <param name="page">Zero-based page.</param>
        /// <param name="perPage">Positive page size.</param>
        /// <param name="teamId">Optional team filter on servers supporting team-scoped jobs.</param>
        /// <param name="cancellationToken">Cancels authentication and the request.</param>
        /// <remarks>Requires permission to read the job type. Team administrators may read access_control_sync jobs for their team with manage_team_access_rules.</remarks>
        Task<IList<Job>> GetJobsByTypeAsync(string jobType, int page = 0, int perPage = 60, string? teamId = null,
            CancellationToken cancellationToken = default);

        /// <summary>Download the server's custom brand image as PNG. Does not require authentication.</summary>
        /// <param name="cancellationToken">Cancels the download.</param>
        /// <returns>The complete PNG image as bytes.</returns>
        /// <remarks>The server returns HTTP 404 if no brand image has been uploaded.</remarks>
        Task<byte[]> GetBrandImageAsync(CancellationToken cancellationToken = default);

        /// <summary>Fetch an image via the configured Mattermost image proxy.</summary>
        /// <remarks>Requires authentication and an enabled image proxy. Accepts an absolute HTTP(S) URL or a root-relative image path on Mattermost.</remarks>
        Task<byte[]> GetImageByUrlAsync(string imageUrl, CancellationToken cancellationToken = default);

        /// <summary>Run a native manual test on an isolated Mattermost instance with testing mode enabled.</summary>
        /// <remarks>Uses a separate transport that does not send or store authentication cookies. A test can create server-side fixtures, including a disposable user and team when both names are provided.</remarks>
        /// <returns>The native redirect location, without following it, or null when the server completes without redirecting.</returns>
        Task<Uri?> RunManualTestAsync(string test, string? uniqueId = null, string? username = null, string? teamName = null,
            CancellationToken cancellationToken = default);

        /// <summary>Replace the server's custom brand image. Requires edit_brand permission.</summary>
        /// <param name="image">Nonempty image bytes, copied before authentication and buffered in memory. Native file-size, format and resolution limits apply.</param>
        /// <param name="fileName">Multipart filename; surrounding whitespace is removed.</param>
        /// <param name="cancellationToken">Cancels authentication and the request, not an upload already accepted by the server.</param>
        /// <remarks>The server converts the image to PNG and may back up an existing image. Changes the server-wide brand image, not a user or team image. Does not enable custom branding or change any server setting.</remarks>
        Task SetBrandImageAsync(byte[] image, string fileName, CancellationToken cancellationToken = default);

        /// <summary>Delete the current custom brand image. Requires Mattermost 5.6 or later and edit_brand permission.</summary>
        /// <param name="cancellationToken">Cancels authentication and the request, not deletion already accepted by the server.</param>
        /// <remarks>A missing image returns HTTP 404. Does not delete native backup images, restore a previous image or disable custom branding.</remarks>
        Task DeleteBrandImageAsync(CancellationToken cancellationToken = default);

        /// <summary>Read installed plugin manifests grouped by activation state. Requires Mattermost 4.4 or later.</summary>
        /// <param name="cancellationToken">Cancels authentication and the request.</param>
        /// <remarks>Requires enabled plugins and sysconsole_read_plugins. Does not return current plugin configuration values.</remarks>
        Task<PluginsResponse> GetPluginsAsync(CancellationToken cancellationToken = default);

        /// <summary>Upload a plugin bundle and return its manifest. The stream is disposed after the request.</summary>
        /// <remarks>Requires plugin uploads and permission to modify plugins. Force permits replacing an installed plugin.</remarks>
        Task<PluginManifest> UploadPluginAsync(string fileName, Stream bundle, bool force = false,
            CancellationToken cancellationToken = default);

        /// <summary>Ask Mattermost to install a plugin from a trusted HTTP or HTTPS URL and return its manifest.</summary>
        /// <remarks>Mattermost downloads the bundle using its own network policy. Requires plugin uploads and permission to modify plugins.</remarks>
        Task<PluginManifest> InstallPluginFromUrlAsync(string downloadUrl, bool force = false, CancellationToken cancellationToken = default);

        /// <summary>Install the latest compatible version of a plugin from the Marketplace and return its manifest.</summary>
        Task<PluginManifest> InstallMarketplacePluginAsync(string pluginId, CancellationToken cancellationToken = default);

        /// <summary>Remove an installed plugin.</summary>
        Task RemovePluginAsync(string pluginId, CancellationToken cancellationToken = default);

        /// <summary>Enable an installed plugin.</summary>
        Task EnablePluginAsync(string pluginId, CancellationToken cancellationToken = default);

        /// <summary>Disable an installed plugin without uninstalling it.</summary>
        Task DisablePluginAsync(string pluginId, CancellationToken cancellationToken = default);

        /// <summary>Connect Mattermost to an already running, trusted plugin process.</summary>
        /// <remarks>Use a client whose HTTP transport targets the Mattermost Local Mode Unix socket. No HTTP session is used.
        /// The plugin metadata must come from the running plugin process.</remarks>
        Task ReattachPluginAsync(PluginManifest manifest, string socketPath, int processId, int protocolVersion, string protocol = "grpc",
            CancellationToken cancellationToken = default);

        /// <summary>Detach a plugin previously attached over Local Mode.</summary>
        /// <remarks>Use a client whose HTTP transport targets the Mattermost Local Mode Unix socket. No HTTP session is used.</remarks>
        Task DetachPluginAsync(string pluginId, CancellationToken cancellationToken = default);

        /// <summary>Read active plugins with web application bundles. Requires Mattermost 4.4 or later.</summary>
        /// <param name="cancellationToken">Cancels authentication and the request.</param>
        /// <remarks>Requires enabled plugins. Server-side executable and settings-schema data are omitted by the server.</remarks>
        Task<IList<PluginManifest>> GetWebappPluginsAsync(CancellationToken cancellationToken = default);

        /// <summary>Read cluster-aware installed plugin runtime states. Requires Mattermost 4.4 or later.</summary>
        /// <param name="cancellationToken">Cancels authentication and the request.</param>
        /// <remarks>Requires enabled plugins and sysconsole_read_plugins. Error details and server paths may be sensitive.</remarks>
        Task<IList<PluginStatus>> GetPluginStatusesAsync(CancellationToken cancellationToken = default);

        /// <summary>Read Marketplace plugin metadata. Requires Mattermost 5.16 or later.</summary>
        /// <param name="filter">Optional search text; empty searches all plugins.</param>
        /// <param name="localOnly">Read local metadata without fetching the remote Marketplace.</param>
        /// <param name="remoteOnly">Read only remote metadata; mutually exclusive with localOnly.</param>
        /// <param name="cancellationToken">Cancels authentication and the request.</param>
        /// <remarks>Requires enabled plugins and Marketplace. Unless remoteOnly is true, requires sysconsole_read_plugins. Returns the native matching list without client-side paging. No plugin is installed or activated.</remarks>
        Task<IList<MarketplacePlugin>> GetMarketplacePluginsAsync(string? filter = null, bool localOnly = false,
            bool remoteOnly = false, CancellationToken cancellationToken = default);

        /// <summary>Read whether a system administrator has visited the Marketplace. Requires Mattermost 5.33 or later.</summary>
        /// <param name="cancellationToken">Cancels authentication and the request.</param>
        /// <remarks>Requires manage_system. Does not mark the Marketplace as visited.</remarks>
        Task<bool> GetMarketplaceVisitedByAdminAsync(CancellationToken cancellationToken = default);

        /// <summary>Record that a system administrator has visited the Plugin Marketplace. Requires Mattermost 5.33 or later.</summary>
        /// <param name="cancellationToken">Cancels authentication and the request.</param>
        /// <remarks>Requires manage_system. Sets the server-wide visit flag to true and broadcasts its update; it does not install plugins or clear the flag.</remarks>
        Task MarkMarketplaceVisitedByAdminAsync(CancellationToken cancellationToken = default);

        /// <summary>Get all roles. Requires Mattermost 5.33 or later and manage_system permission.</summary>
        /// <param name="cancellationToken">Cancels authentication and the request.</param>
        Task<IList<Role>> GetRolesAsync(CancellationToken cancellationToken = default);

        /// <summary>Get a role by identifier. Requires Mattermost 4.9 or later and authentication.</summary>
        /// <param name="roleId">Role identifier; surrounding whitespace is removed.</param>
        /// <param name="cancellationToken">Cancels authentication and the request.</param>
        Task<Role> GetRoleAsync(string roleId, CancellationToken cancellationToken = default);

        /// <summary>Get a role by name. Requires Mattermost 4.9 or later and authentication.</summary>
        /// <param name="roleName">Role name; surrounding whitespace is removed and case is preserved.</param>
        /// <param name="cancellationToken">Cancels authentication and the request.</param>
        Task<Role> GetRoleByNameAsync(string roleName, CancellationToken cancellationToken = default);

        /// <summary>Get roles by name. Requires Mattermost 4.9 or later and authentication.</summary>
        /// <param name="roleNames">Nonempty collection of up to 100 distinct names; whitespace and duplicate names are removed.</param>
        /// <param name="cancellationToken">Cancels authentication and the request.</param>
        /// <returns>Matching roles. Input order is not preserved; missing names may be omitted.</returns>
        Task<IList<Role>> GetRolesByNamesAsync(IEnumerable<string> roleNames, CancellationToken cancellationToken = default);

        /// <summary>Check server health without authentication. Requires Mattermost 3.10 or later.</summary>
        /// <param name="checkBackends">Ask the server to test database and file-storage connectivity.</param>
        /// <param name="useRestSemantics">Return an unhealthy status as data instead of an HTTP error. Requires Mattermost 9.6 or later when true.</param>
        /// <param name="cancellationToken">Cancels the request.</param>
        /// <returns>Server status, optional backend statuses, and mobile client requirements.</returns>
        /// <remarks>By default, an unhealthy server returns HTTP 500 and throws MattermostClientException. Backend checks perform test writes on the server. No login or user-profile request is made.</remarks>
        Task<SystemStatusResponse> GetSystemStatusAsync(bool checkBackends = false, bool useRestSemantics = false,
            CancellationToken cancellationToken = default);

        /// <summary>Get server-supported timezone names. Requires authentication and Mattermost 3.10 or later.</summary>
        /// <param name="cancellationToken">Cancels authentication and the request.</param>
        /// <returns>Timezone names, such as Europe/Berlin.</returns>
        Task<IList<string>> GetSupportedTimezonesAsync(CancellationToken cancellationToken = default);

        /// <summary>Get the configuration subset exposed to Mattermost clients. Does not change server settings.</summary>
        /// <param name="authenticated">Use the current account to request additional client settings. False makes no login request and does not send the saved token.</param>
        /// <param name="cancellationToken">Cancels the request and, when requested, authentication.</param>
        /// <returns>Native string values, including booleans and numbers encoded as strings. Keys vary with server version and configuration.</returns>
        Task<IDictionary<string, string>> GetClientConfigAsync(bool authenticated = false, CancellationToken cancellationToken = default);

        /// <summary>Get the license subset exposed to Mattermost clients. Does not activate or change a license.</summary>
        /// <param name="authenticated">Use the current account. Additional information requires read_license_information permission. False makes no login request and does not send the saved token.</param>
        /// <param name="cancellationToken">Cancels the request and, when requested, authentication.</param>
        /// <returns>Native string values. The server determines which license fields are visible.</returns>
        Task<IDictionary<string, string>> GetClientLicenseAsync(bool authenticated = false, CancellationToken cancellationToken = default);

        /// <summary>Validate a signed license file and read its metadata without applying it. Requires Mattermost 10.9 or later.</summary>
        /// <remarks>Requires manage_license_information and an unrestricted administrator session. Returned metadata can include customer information.</remarks>
        Task<ServerLicense> PreviewServerLicenseAsync(byte[] licenseFile, string fileName, CancellationToken cancellationToken = default);

        /// <summary>Apply a signed license file and return its metadata.</summary>
        /// <remarks>Requires manage_license_information and an unrestricted administrator session. Installing a license changes the active entitlements.</remarks>
        Task<ServerLicense> UploadServerLicenseAsync(byte[] licenseFile, string fileName, CancellationToken cancellationToken = default);

        /// <summary>Remove the active server license. Requires manage_license_information and an unrestricted administrator session.</summary>
        /// <remarks>The server may fall back to its built-in edition entitlements after removal.</remarks>
        Task RemoveServerLicenseAsync(CancellationToken cancellationToken = default);

        /// <summary>Ask the server to obtain and install an Enterprise trial license.</summary>
        /// <remarks>Requires manage_license_information, an unrestricted administrator session, and trial eligibility. The server contacts its licensing service and shares server and account details; supplying contact information also includes that data. Explicit terms acceptance is required by the server. Marketing email consent is optional.</remarks>
        Task RequestTrialLicenseAsync(int users, bool termsAccepted, bool receiveEmailsAccepted = false, TrialLicenseContact? contact = null,
            CancellationToken cancellationToken = default);

        /// <summary>Read the last trial license as native client license fields.</summary>
        /// <remarks>Requires an authenticated session. When no previous trial exists, the server reports IsLicensed=false. The server may omit identifying fields based on permissions.</remarks>
        Task<IDictionary<string, string>> GetPreviousTrialLicenseAsync(CancellationToken cancellationToken = default);

        /// <summary>Get the monthly active user load relative to the licensed user limit. Requires authentication and Mattermost 10.8 or later.</summary>
        /// <param name="cancellationToken">Cancels authentication and the request.</param>
        /// <returns>Ratio multiplied by 1000 and rounded: 1000 represents 100 percent. Returns zero when no license or licensed user limit is present. Bot and deleted accounts are excluded.</returns>
        Task<long> GetLicenseLoadMetricAsync(CancellationToken cancellationToken = default);

        /// <summary>Get the latest custom terms of service. Requires authentication and Mattermost 5.4 or later.</summary>
        /// <remarks>A server without published terms returns a native HTTP 404 error.</remarks>
        Task<TermsOfService> GetTermsOfServiceAsync(CancellationToken cancellationToken = default);

        /// <summary>Publish custom terms of service. Requires manage_system, a supporting license and Mattermost 5.4 or later.</summary>
        /// <param name="text">Nonblank text; surrounding whitespace is removed.</param>
        /// <param name="cancellationToken">Cancels authentication and the request.</param>
        /// <remarks>Identical text returns the existing version. Does not enable enforcement or change server settings. New versions may require users to accept again according to server policy.</remarks>
        Task<TermsOfService> CreateTermsOfServiceAsync(string text, CancellationToken cancellationToken = default);

        /// <summary>Submit client performance measurements. Requires authentication and Mattermost 9.9 or later.</summary>
        /// <param name="report">Native report, copied before authentication. Timestamps are Unix milliseconds; labels are string maps.</param>
        /// <param name="cancellationToken">Cancels authentication and the request, not already recorded samples.</param>
        /// <remarks>The server returns success without recording data when client metrics or its backend are disabled. Unknown metric names are ignored. HTTP success does not confirm recording; this method does not enable metrics or change server settings.</remarks>
        Task SubmitPerformanceReportAsync(PerformanceReport report, CancellationToken cancellationToken = default);
    }
}
