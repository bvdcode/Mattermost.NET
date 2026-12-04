using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Mattermost.Models.Cloud
{
    /// <summary>A Cloud subscription. Billing-only fields may be absent or empty.</summary>
    public class CloudSubscription
    {
        /// <summary>Subscription identifier.</summary>
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        /// <summary>Customer identifier.</summary>
        [JsonPropertyName("customer_id")]
        public string CustomerId { get; set; } = string.Empty;

        /// <summary>Product identifier.</summary>
        [JsonPropertyName("product_id")]
        public string ProductId { get; set; } = string.Empty;

        /// <summary>Subscribed add-on identifiers.</summary>
        [JsonPropertyName("add_ons")]
        public IReadOnlyList<string>? AddOns { get; set; }

        /// <summary>Native subscription start timestamp.</summary>
        [JsonPropertyName("start_at")]
        public long StartAt { get; set; }

        /// <summary>Native subscription end timestamp.</summary>
        [JsonPropertyName("end_at")]
        public long EndAt { get; set; }

        /// <summary>Native creation timestamp.</summary>
        [JsonPropertyName("create_at")]
        public long CreatedAt { get; set; }

        /// <summary>Licensed seat count.</summary>
        [JsonPropertyName("seats")]
        public int Seats { get; set; }

        /// <summary>Native subscription status.</summary>
        [JsonPropertyName("status")]
        public string Status { get; set; } = string.Empty;

        /// <summary>Workspace DNS name.</summary>
        [JsonPropertyName("dns")]
        public string Dns { get; set; } = string.Empty;

        /// <summary>Last invoice, when visible.</summary>
        [JsonPropertyName("last_invoice")]
        public CloudInvoice? LastInvoice { get; set; }

        /// <summary>Upcoming invoice, when visible.</summary>
        [JsonPropertyName("upcoming_invoice")]
        public CloudInvoice? UpcomingInvoice { get; set; }

        /// <summary>Native free-trial flag as a string.</summary>
        [JsonPropertyName("is_free_trial")]
        public string IsFreeTrial { get; set; } = string.Empty;

        /// <summary>Native trial end timestamp.</summary>
        [JsonPropertyName("trial_end_at")]
        public long TrialEndAt { get; set; }

        /// <summary>Native delinquency timestamp, when applicable.</summary>
        [JsonPropertyName("delinquent_since")]
        public long? DelinquentSince { get; set; }

        /// <summary>Original licensed seat count.</summary>
        [JsonPropertyName("originally_licensed_seats")]
        public int OriginallyLicensedSeats { get; set; }

        /// <summary>Native compliance block flag as a string.</summary>
        [JsonPropertyName("compliance_blocked")]
        public string ComplianceBlocked { get; set; } = string.Empty;

        /// <summary>Native billing type.</summary>
        [JsonPropertyName("billing_type")]
        public string BillingType { get; set; } = string.Empty;

        /// <summary>Whether this is a Cloud Preview subscription.</summary>
        [JsonPropertyName("is_cloud_preview")]
        public bool IsCloudPreview { get; set; }
    }
}
