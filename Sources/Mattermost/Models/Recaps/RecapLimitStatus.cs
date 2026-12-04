using System.Text.Json.Serialization;

namespace Mattermost.Models.Recaps
{
    /// <summary>The signed-in user's current recap limits and usage.</summary>
    public class RecapLimitStatus
    {
        /// <summary>Effective limits after applying server overrides.</summary>
        [JsonPropertyName("effective_limits")]
        public EffectiveRecapLimits EffectiveLimits { get; set; } = new EffectiveRecapLimits();

        /// <summary>Current daily usage.</summary>
        [JsonPropertyName("daily")]
        public RecapDailyUsage Daily { get; set; } = new RecapDailyUsage();

        /// <summary>Current cooldown state.</summary>
        [JsonPropertyName("cooldown")]
        public RecapCooldown Cooldown { get; set; } = new RecapCooldown();
    }
}
