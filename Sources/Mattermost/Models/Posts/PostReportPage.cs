using System.Collections.Generic;

namespace Mattermost.Models.Posts
{
    /// <summary>A page of report posts in server order and its optional pagination cursor.</summary>
    public class PostReportPage
    {
        /// <summary>Posts on the requested page.</summary>
        public IReadOnlyList<ReportedPost> Posts { get; set; } = new List<ReportedPost>();

        /// <summary>Opaque cursor for the next page, or null if the server has no more pages.</summary>
        public string? NextCursor { get; set; }
    }
}
