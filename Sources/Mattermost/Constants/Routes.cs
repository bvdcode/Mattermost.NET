namespace Mattermost.Constants
{
    internal static class Routes
    {
        private const string version = "/api/v4";
        internal const string Plugins = "/plugins";
        internal const string CallsPlugin = Plugins + "/com.mattermost.calls";
        internal const string Dialogs = version + "/actions/dialogs";
        internal const string Users = version + "/users";
        internal const string PropertyGroups = version + "/properties/groups";
        internal const string HealthFindings = version + "/health/findings";
        internal const string ComplianceReports = version + "/compliance/reports";
        internal const string DataRetention = version + "/data_retention";
        internal const string CustomProfileAttributes = version + "/custom_profile_attributes";
        internal const string Bots = version + "/bots";
        internal const string Jobs = version + "/jobs";
        internal const string CorePlugins = version + "/plugins";
        internal const string BrandImage = version + "/brand/image";
        internal const string RedirectLocation = version + "/redirect_location";
        internal const string SharedChannels = version + "/sharedchannels";
        internal const string RemoteClusters = version + "/remotecluster";
        internal const string UserAccessTokens = Users + "/tokens";
        internal const string Posts = version + "/posts";
        internal const string Drafts = version + "/drafts";
        internal const string Commands = version + "/commands";
        internal const string OAuthApps = version + "/oauth/apps";
        internal const string OutgoingOAuthConnections = version + "/oauth/outgoing_connections";
        internal const string OAuthServerMetadata = "/.well-known/oauth-authorization-server";
        internal const string IncomingWebhooks = version + "/hooks/incoming";
        internal const string OutgoingWebhooks = version + "/hooks/outgoing";
        internal const string Reactions = version + "/reactions";
        internal const string Emojis = version + "/emoji";
        internal const string Roles = version + "/roles";
        internal const string Permissions = version + "/permissions";
        internal const string Teams = version + "/teams";
        internal const string PublicFiles = "/files";
        internal const string Files = version + PublicFiles;
        internal const string Uploads = version + "/uploads";
        internal const string System = version + "/system";
        internal const string ServerLogs = version + "/logs";
        internal const string ServerAudits = version + "/audits";
        internal const string ServerAnalytics = version + "/analytics/old";
        internal const string ServerBusy = version + "/server_busy";
        internal const string Config = version + "/config";
        internal const string Caches = version + "/caches";
        internal const string Database = version + "/database";
        internal const string SiteUrlTest = version + "/site_url/test";
        internal const string FileStoreTest = version + "/file/test";
        internal const string NotificationTest = version + "/notifications/test";
        internal const string Usage = version + "/usage";
        internal const string UserReports = version + "/reports/users";
        internal const string EnterpriseUpgrade = version + "/upgrade_to_enterprise";
        internal const string Imports = version + "/imports";
        internal const string Exports = version + "/exports";
        internal const string Schemes = version + "/schemes";
        internal const string Groups = version + "/groups";
        internal const string TermsOfService = version + "/terms_of_service";
        internal const string ClientPerformance = version + "/client_perf";
        internal const string ServerLimits = version + "/limits/server";
        internal const string LatestVersion = version + "/latest_version";
        internal const string ClientConfig = version + "/config/client";
        internal const string License = version + "/license";
        internal const string Channels = version + "/channels";
        internal const string WebSocket = version + "/websocket";
        internal const string GroupChannels = Channels + "/group";
        internal const string DefaultBaseUrl = "https://community.mattermost.com";
    }
}
