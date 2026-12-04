using System.Text.Json.Serialization;

namespace Mattermost.Models.Cloud
{
    /// <summary>Editable Cloud customer information.</summary>
    public class CloudCustomerInfo
    {
        /// <summary>Customer name.</summary>
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        /// <summary>Billing email address.</summary>
        [JsonPropertyName("email")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? Email { get; set; }

        /// <summary>Billing contact's given name.</summary>
        [JsonPropertyName("contact_first_name")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? ContactFirstName { get; set; }

        /// <summary>Billing contact's family name.</summary>
        [JsonPropertyName("contact_last_name")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? ContactLastName { get; set; }

        /// <summary>Employee count.</summary>
        [JsonPropertyName("num_employees")]
        public int NumEmployees { get; set; }

        /// <summary>Native alternative payment method.</summary>
        [JsonPropertyName("monthly_subscription_alt_payment_method")]
        public string MonthlySubscriptionAltPaymentMethod { get; set; } = string.Empty;
    }
}
