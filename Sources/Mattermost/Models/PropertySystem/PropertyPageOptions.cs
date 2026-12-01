namespace Mattermost.Models.PropertySystem
{
    /// <summary>Cursor-based page and change filters for native property lists.</summary>
    public class PropertyPageOptions
    {
        /// <summary>Optional positive Unix millisecond cutoff for updates, including deletions. Zero uses creation order.</summary>
        public long Since { get; set; }

        /// <summary>Identifier of the last field or value on the preceding page.</summary>
        public string? CursorId { get; set; }

        /// <summary>Creation time of the last item, or its update time when Since is positive.</summary>
        public long? CursorTimestamp { get; set; }

        /// <summary>Maximum results requested. Null uses the server default.</summary>
        public int? PerPage { get; set; }
    }
}
