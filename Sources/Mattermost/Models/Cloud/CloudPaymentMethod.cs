using System.Text.Json.Serialization;

namespace Mattermost.Models.Cloud
{
    /// <summary>Non-secret summary of a Cloud customer's payment method.</summary>
    public class CloudPaymentMethod
    {
        /// <summary>Native payment method type.</summary>
        [JsonPropertyName("type")]
        public string Type { get; set; } = string.Empty;

        /// <summary>Last four digits, when present.</summary>
        [JsonPropertyName("last_four")]
        public string LastFour { get; set; } = string.Empty;

        /// <summary>Expiration month.</summary>
        [JsonPropertyName("exp_month")]
        public int ExpirationMonth { get; set; }

        /// <summary>Expiration year.</summary>
        [JsonPropertyName("exp_year")]
        public int ExpirationYear { get; set; }

        /// <summary>Card brand.</summary>
        [JsonPropertyName("card_brand")]
        public string CardBrand { get; set; } = string.Empty;

        /// <summary>Payment method name.</summary>
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;
    }
}
