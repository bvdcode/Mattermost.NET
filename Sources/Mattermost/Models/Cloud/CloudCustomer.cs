using System.Text.Json.Serialization;

namespace Mattermost.Models.Cloud
{
    /// <summary>Cloud customer and billing metadata.</summary>
    public class CloudCustomer : CloudCustomerInfo
    {
        /// <summary>Customer identifier.</summary>
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        /// <summary>Identifier of the creator.</summary>
        [JsonPropertyName("creator_id")]
        public string CreatorId { get; set; } = string.Empty;

        /// <summary>Native creation timestamp.</summary>
        [JsonPropertyName("create_at")]
        public long CreatedAt { get; set; }

        /// <summary>Billing address.</summary>
        [JsonPropertyName("billing_address")]
        public CloudAddress? BillingAddress { get; set; }

        /// <summary>Company address.</summary>
        [JsonPropertyName("company_address")]
        public CloudAddress? CompanyAddress { get; set; }

        /// <summary>Payment method summary.</summary>
        [JsonPropertyName("payment_method")]
        public CloudPaymentMethod? PaymentMethod { get; set; }
    }
}
