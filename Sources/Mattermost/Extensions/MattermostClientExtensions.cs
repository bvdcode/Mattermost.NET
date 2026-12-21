using Mattermost.Models.Posts;
using Mattermost.Models.Responses;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Mattermost.Extensions
{
    /// <summary>
    /// Extensions for the <see cref="IMattermostClient"/> interface to retrieve all posts in a channel.
    /// </summary>
    public static class MattermostClientExtensions
    {
        /// <summary>
        /// Retrieves all posts in a channel, including deleted posts.
        /// </summary>
        /// <param name="client">The Mattermost client.</param>
        /// <param name="channelId">The identifier of the channel.</param>
        /// <returns>A collection of <see cref="Post"/> objects representing all posts in the channel.</returns>
        /// <remarks>Replies follow their root in chronological order. Replies without a visible root are retained.</remarks>
        public static async Task<IEnumerable<Post>> GetAllChannelPostsAsync(this IMattermostClient client, string channelId)
        {
            Dictionary<string, Post> allPosts = new Dictionary<string, Post>(StringComparer.Ordinal);
            int page = 0;
            while (true)
            {
                ChannelPostsResponse postsResponse = await client.GetChannelPostsAsync(channelId, page++, includeDeleted: true).ConfigureAwait(false);
                if (postsResponse.Posts.Count == 0)
                {
                    break;
                }
                foreach (Post item in postsResponse.Posts.Values)
                {
                    if (!allPosts.ContainsKey(item.Id))
                    {
                        allPosts.Add(item.Id, item);
                    }
                }
                if (page > 100000) // Prevent infinite loop in case of an error
                {
                    throw new Exception("Too many pages - possible infinite loop detected.");
                }
            }
            return GroupChannelPosts(allPosts);
        }

        private static List<Post> GroupChannelPosts(IReadOnlyDictionary<string, Post> postsById)
        {
            Post[] ordered = postsById.Values.OrderBy(post => post.CreatedAt).ToArray();
            var replies = ordered.Where(post => !post.IsRoot).ToLookup(post => post.RootId);
            List<Post> result = new List<Post>(ordered.Length);
            foreach (Post post in ordered)
            {
                if (post.IsRoot)
                {
                    result.Add(post);
                    result.AddRange(replies[post.Id]);
                }
                else if (!postsById.TryGetValue(post.RootId!, out Post root) || !root.IsRoot)
                {
                    result.Add(post);
                }
            }
            return result;
        }
    }
}
