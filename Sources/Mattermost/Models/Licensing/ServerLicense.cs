using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Mattermost.Models.Licensing
{
    /// <summary>Metadata returned when applying or previewing a signed Mattermost license.</summary>
    public class ServerLicense
    {
        /// <summary>License identifier.</summary>
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        /// <summary>Issue time in Unix milliseconds.</summary>
        [JsonPropertyName("issued_at")]
        public long IssuedAt { get; set; }

        /// <summary>Start time in Unix milliseconds.</summary>
        [JsonPropertyName("starts_at")]
        public long StartsAt { get; set; }

        /// <summary>Expiry time in Unix milliseconds.</summary>
        [JsonPropertyName("expires_at")]
        public long ExpiresAt { get; set; }

        /// <summary>Customer metadata when present.</summary>
        [JsonPropertyName("customer")]
        public LicenseCustomer? Customer { get; set; }

        /// <summary>Native feature entitlements, including boolean flags and numeric user limits.</summary>
        [JsonPropertyName("features")]
        public IReadOnlyDictionary<string, JsonElement>? Features { get; set; }

        /// <summary>Full product SKU name.</summary>
        [JsonPropertyName("sku_name")]
        public string SkuName { get; set; } = string.Empty;

        /// <summary>Short product SKU identifier.</summary>
        [JsonPropertyName("sku_short_name")]
        public string SkuShortName { get; set; } = string.Empty;

        /// <summary>Whether this is a trial license.</summary>
        [JsonPropertyName("is_trial")]
        public bool IsTrial { get; set; }

        /// <summary>Whether this license is for a government SKU.</summary>
        [JsonPropertyName("is_gov_sku")]
        public bool IsGovernmentSku { get; set; }

        /// <summary>Whether this license is restricted to non-production use.</summary>
        [JsonPropertyName("is_non_production")]
        public bool IsNonProduction { get; set; }

        /// <summary>Whether the license enforces a seat count.</summary>
        [JsonPropertyName("is_seat_count_enforced")]
        public bool IsSeatCountEnforced { get; set; }

        /// <summary>Additional seats allowed by the license, if specified.</summary>
        [JsonPropertyName("extra_users")]
        public int? ExtraUsers { get; set; }

        /// <summary>Native numeric usage limits, when present.</summary>
        [JsonPropertyName("limits")]
        public IReadOnlyDictionary<string, long>? Limits { get; set; }

        /// <summary>Separately licensed add-ons, when present.</summary>
        [JsonPropertyName("add_ons")]
        public IReadOnlyList<string>? AddOns { get; set; }
    }
}
