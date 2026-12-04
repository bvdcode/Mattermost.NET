namespace Mattermost.Enums
{
    /// <summary>Available post rewrite operations.</summary>
    public enum PostRewriteAction
    {
        /// <summary>Use a caller-provided prompt.</summary>
        Custom,

        /// <summary>Shorten the message.</summary>
        Shorten,

        /// <summary>Expand the message.</summary>
        Elaborate,

        /// <summary>Improve the writing.</summary>
        ImproveWriting,

        /// <summary>Correct spelling.</summary>
        FixSpelling,

        /// <summary>Simplify the wording.</summary>
        Simplify,

        /// <summary>Summarize the message.</summary>
        Summarize
    }
}
