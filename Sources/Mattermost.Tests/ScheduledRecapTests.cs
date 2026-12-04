using Mattermost.Enums;
using Mattermost.Models.Recaps;
using System.Net;
using System.Text.Json;

namespace Mattermost.Tests
{
    public class ScheduledRecapTests
    {
        private const string nativeSchedule = """
            {"id":"schedule","user_id":"owner","title":"Weekly recap","days_of_week":62,"time_of_day":"09:00","timezone":"Etc/UTC",
             "time_period":"last_week","channel_mode":"specific","channel_ids":["channel-1"],"agent_id":"agent-1",
             "next_run_at":1795000000000,"run_count":3,"last_run_at":1794000000000,"is_recurring":true,"enabled":false}
            """;

        [TestCase("POST", false)]
        [TestCase("PUT", true)]
        public async Task SendsOnlyWritableScheduleSettingsAsync(string method, bool allUnreads)
        {
            using HttpClient http = ApiTestHttp.Create(async (request, token) =>
            {
                Assert.That(request.Method.Method, Is.EqualTo(method));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo(allUnreads
                    ? "/chat/api/v4/scheduled_recaps/schedule" : "/chat/api/v4/scheduled_recaps"));
                using JsonDocument body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));
                JsonElement json = body.RootElement;
                Assert.Multiple(() =>
                {
                    Assert.That(json.GetProperty("title").GetString(), Is.EqualTo("Weekly recap"));
                    Assert.That(json.GetProperty("days_of_week").GetInt32(), Is.EqualTo(62));
                    Assert.That(json.GetProperty("time_of_day").GetString(), Is.EqualTo("09:00"));
                    Assert.That(json.GetProperty("timezone").GetString(), Is.EqualTo("Etc/UTC"));
                    Assert.That(json.GetProperty("time_period").GetString(), Is.EqualTo(allUnreads ? "since_last_read" : "last_week"));
                    Assert.That(json.GetProperty("agent_id").GetString(), Is.EqualTo("agent-1"));
                    Assert.That(json.GetProperty("is_recurring").GetBoolean(), Is.True);
                    Assert.That(json.TryGetProperty("user_id", out _), Is.False);
                    Assert.That(json.TryGetProperty("enabled", out _), Is.False);
                    Assert.That(json.TryGetProperty("id", out _), Is.False);
                    Assert.That(json.TryGetProperty("next_run_at", out _), Is.False);
                    Assert.That(json.TryGetProperty("run_count", out _), Is.False);
                    Assert.That(json.TryGetProperty("channel_ids", out JsonElement channels), Is.EqualTo(!allUnreads));
                    Assert.That(json.GetProperty("channel_mode").GetString(), Is.EqualTo(allUnreads ? "all_unreads" : "specific"));
                    if (!allUnreads)
                    {
                        Assert.That(channels[0].GetString(), Is.EqualTo("channel-1"));
                    }
                });
                return ApiTestHttp.Json(allUnreads ? HttpStatusCode.OK : HttpStatusCode.Created, nativeSchedule);
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            ScheduledRecap settings = JsonSerializer.Deserialize<ScheduledRecap>(nativeSchedule)!;
            if (allUnreads)
            {
                settings.ChannelIds = null;
                settings.ChannelMode = ScheduledRecapChannelMode.AllUnreads;
                settings.TimePeriod = RecapTimePeriod.SinceLastRead;
            }
            ScheduledRecap result = allUnreads
                ? await client.UpdateScheduledRecapAsync(settings.Id, settings)
                : await client.CreateScheduledRecapAsync(settings);
            Assert.Multiple(() =>
            {
                Assert.That(result.Id, Is.EqualTo("schedule"));
                Assert.That(result.TimePeriod, Is.EqualTo(RecapTimePeriod.LastWeek));
                Assert.That(result.DaysOfWeek, Is.EqualTo(RecapScheduleDays.Weekdays));
                Assert.That(result.Enabled, Is.False);
                Assert.That(result.RunCount, Is.EqualTo(3));
                Assert.That(result.NextRunAt, Is.EqualTo(1795000000000L));
            });
        }

        [TestCase("list", "GET", "?page=1&per_page=10")]
        [TestCase("get", "GET", "/schedule")]
        [TestCase("pause", "POST", "/schedule/pause")]
        [TestCase("resume", "POST", "/schedule/resume")]
        [TestCase("delete", "DELETE", "/schedule")]
        public async Task SendsBodylessScheduleOperationsAsync(string action, string method, string pathSuffix)
        {
            using HttpClient http = ApiTestHttp.Create((request, _) =>
            {
                Assert.That(request.Method.Method, Is.EqualTo(method));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo("/chat/api/v4/scheduled_recaps" + pathSuffix));
                Assert.That(request.Content, Is.Null);
                string body = action switch
                {
                    "list" => "[" + nativeSchedule + "]",
                    "delete" => """{"status":"OK"}""",
                    _ => nativeSchedule
                };
                return Task.FromResult(ApiTestHttp.Json(HttpStatusCode.OK, body));
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            if (action == "delete")
            {
                await client.DeleteScheduledRecapAsync("schedule");
                return;
            }
            ScheduledRecap result = action switch
            {
                "list" => (await client.GetScheduledRecapsAsync(1, 10)).Single(),
                "get" => await client.GetScheduledRecapAsync("schedule"),
                "pause" => await client.PauseScheduledRecapAsync("schedule"),
                "resume" => await client.ResumeScheduledRecapAsync("schedule"),
                _ => throw new AssertionException("Unexpected schedule operation.")
            };
            Assert.That(result.Id, Is.EqualTo("schedule"));
        }

        [TestCase("9:00")]
        [TestCase("24:00")]
        [TestCase("12:60")]
        public async Task RejectsNonNativeClockValuesAsync(string timeOfDay)
        {
            using HttpClient http = ApiTestHttp.RejectRequests();
            using MattermostClient client = ApiTestHttp.Client(http);
            ScheduledRecap settings = JsonSerializer.Deserialize<ScheduledRecap>(nativeSchedule)!;
            settings.TimeOfDay = timeOfDay;
            await Assert.ThrowsAsync<ArgumentException>(() => client.CreateScheduledRecapAsync(settings));
        }
    }
}
