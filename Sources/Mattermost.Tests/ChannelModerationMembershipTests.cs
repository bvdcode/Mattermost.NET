using Mattermost.Exceptions;
using Mattermost.Models.Channels;
using Mattermost.Models.Users;
using System.Net;

namespace Mattermost.Tests
{
    [TestFixture]
    internal class ChannelModerationMembershipTests
    {
        private const string Channel = "/chat/api/v4/channels/channel-1";
        private const string Team = "/chat/api/v4/teams/team-1";
        private const string Moderation = "[{\"name\":\"create_post\",\"roles\":{\"guests\":{\"value\":false,\"enabled\":true}," +
            "\"members\":{\"value\":true,\"enabled\":false}}}]";

        [Test]
        public async Task GroupMemberCounts_UsesTimeZoneFlagAndReadsLongCounts()
        {
            using HttpClient http = ApiTestHttp.Create((request, _) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Get));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo(Channel + "/member_counts_by_group?include_timezones=true"));
                return Task.FromResult(ApiTestHttp.Json(HttpStatusCode.OK,
                    "[{\"group_id\":\"group-1\",\"channel_member_count\":3000000000,\"channel_member_timezones_count\":11}]"));
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            ChannelMemberCountByGroup result = (await client.GetChannelMemberCountsByGroupAsync("channel-1", includeTimezones: true)).Single();
            Assert.That(result.GroupId, Is.EqualTo("group-1"));
            Assert.That(result.MemberCount, Is.EqualTo(3000000000L));
            Assert.That(result.MemberTimezonesCount, Is.EqualTo(11));
        }

        [TestCase(false, Channel)]
        [TestCase(true, Team)]
        public async Task MembersOutsideGroups_UsesSharedQueryAndPreservesUserGroupData(bool inTeam, string route)
        {
            using HttpClient http = ApiTestHttp.Create((request, _) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Get));
                Assert.That(request.RequestUri!.PathAndQuery,
                    Is.EqualTo(route + "/members_minus_group_members?page=2&per_page=20&group_ids=group-1%2Cgroup-2"));
                return Task.FromResult(ApiTestHttp.Json(HttpStatusCode.OK, "{\"total_count\":81,\"users\":[{\"id\":\"user-1\"," +
                    "\"scheme_admin\":true,\"username\":\"member\",\"groups\":[{\"id\":\"other-group\",\"display_name\":\"Other\"}]}]}"));
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            string[] ids = ["group-1", " group-2 "];
            UsersWithGroupsPage result = inTeam
                ? await client.GetTeamMembersOutsideGroupsAsync("team-1", ids, page: 2, perPage: 20)
                : await client.GetChannelMembersOutsideGroupsAsync("channel-1", ids, page: 2, perPage: 20);
            Assert.That(result.TotalCount, Is.EqualTo(81));
            UserWithGroups user = result.Users!.Single();
            Assert.That(user.Id, Is.EqualTo("user-1"));
            Assert.That(user.SchemeAdmin, Is.True);
            Assert.That(user.Groups!.Single().Id, Is.EqualTo("other-group"));
        }

        [Test]
        public async Task GetModerations_ReadsRolePermissionsAndWhetherTheyCanChange()
        {
            using HttpClient http = ApiTestHttp.Create((request, _) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Get));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo(Channel + "/moderations"));
                return Task.FromResult(ApiTestHttp.Json(HttpStatusCode.OK, Moderation));
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            ChannelModeration result = (await client.GetChannelModerationsAsync("channel-1")).Single();
            Assert.That(result.Name, Is.EqualTo("create_post"));
            Assert.That(result.Roles!.Guests!.Value, Is.False);
            Assert.That(result.Roles.Guests.Enabled, Is.True);
            Assert.That(result.Roles.Members!.Enabled, Is.False);
        }

        [Test]
        public async Task PatchModerations_UsesPutAndSendsFalseWithoutChangingOmittedRoles()
        {
            using HttpClient http = ApiTestHttp.Create(async (request, _) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Put));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo(Channel + "/moderations/patch"));
                Assert.That(await request.Content!.ReadAsStringAsync(), Is.EqualTo("[{\"name\":\"create_post\",\"roles\":{\"guests\":false}}]"));
                return ApiTestHttp.Json(HttpStatusCode.OK, Moderation);
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            ChannelModeration result = (await client.PatchChannelModerationsAsync("channel-1",
                [new ChannelModerationPatch { Name = "create_post", Guests = false }])).Single();
            Assert.That(result.Roles!.Members!.Value, Is.True);
        }

        [Test]
        public async Task GetManagedCategories_ReturnsChannelToCategoryMap()
        {
            using HttpClient http = ApiTestHttp.Create((request, _) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Get));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo(Team + "/channels/managed_categories"));
                return Task.FromResult(ApiTestHttp.Json(HttpStatusCode.OK, "{\"channel-1\":\"Operations\"}"));
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            IDictionary<string, string> result = await client.GetTeamManagedChannelCategoriesAsync("team-1");
            Assert.That(result["channel-1"], Is.EqualTo("Operations"));
        }

        [TestCase(true, "{\"autotranslation_disabled\":true}")]
        [TestCase(false, "{\"autotranslation_disabled\":false}")]
        public async Task SetAutoTranslation_DisablesOrRestoresReadTranslationForUser(bool disabled, string body)
        {
            using HttpClient http = ApiTestHttp.Create(async (request, _) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Put));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo(Channel + "/members/user-1/autotranslation"));
                Assert.That(await request.Content!.ReadAsStringAsync(), Is.EqualTo(body));
                return ApiTestHttp.Json(HttpStatusCode.OK, "{\"status\":\"OK\"}");
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            await client.SetChannelMemberAutoTranslationDisabledAsync("channel-1", "user-1", disabled);
        }

        [Test]
        public async Task InvalidGroupAndPermissionLists_DoNotSendRequests()
        {
            using HttpClient http = ApiTestHttp.RejectRequests();
            using MattermostClient client = ApiTestHttp.Client(http);
            await Assert.ThrowsAsync<ArgumentException>(() => client.GetTeamMembersOutsideGroupsAsync("team-1", Array.Empty<string>()));
            await Assert.ThrowsAsync<ArgumentException>(() => client.GetChannelMembersOutsideGroupsAsync("channel-1", ["one,two"]));
            await Assert.ThrowsAsync<ArgumentException>(() => client.PatchChannelModerationsAsync("channel-1",
                [new ChannelModerationPatch { Name = "create_post" }]));
        }

        [Test]
        public async Task GetModerations_PreservesNativeLicenseError()
        {
            const string body = "{\"id\":\"api.channel.get_channel_moderations.license.error\",\"message\":\"A license is required\"}";
            using HttpClient http = ApiTestHttp.Create((_, _) => Task.FromResult(ApiTestHttp.Json(HttpStatusCode.Forbidden, body)));
            using MattermostClient client = ApiTestHttp.Client(http);
            MattermostClientException? error = await Assert.ThrowsAsync<MattermostClientException>(() => client.GetChannelModerationsAsync("channel-1"));
            Assert.That(error, Is.Not.Null);
            Assert.That(error.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
            Assert.That(error.ResponseJson, Is.EqualTo(body));
        }
    }
}
