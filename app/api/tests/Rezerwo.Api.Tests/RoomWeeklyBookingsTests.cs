using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Dapper;
using Microsoft.Extensions.DependencyInjection;
using Rezerwo.Api.Infrastructure;

namespace Rezerwo.Api.Tests;

// ApiFactory clock: 2026-12-01T09:00:00Z (Tuesday). The seed puts 4 confirmed bookings
// in each of rooms 1-5 (Warsaw) between 2 and 6 December and none in Lisbon this week.
[TestFixture]
public sealed class RoomWeeklyBookingsTests
{
    [Test]
    public async Task Admin_gets_weekly_counts_for_all_active_rooms()
    {
        using var app = new ApiFactory();
        using var client = Client(app, "9");

        var counts = await WeeklyCounts(client);

        Assert.That(
            counts,
            Is.EqualTo(
                new Dictionary<int, int>
                {
                    [1] = 4,
                    [2] = 4,
                    [3] = 4,
                    [4] = 4,
                    [5] = 4,
                    [7] = 0,
                    [8] = 0,
                    [9] = 0,
                }
            )
        );
    }

    [Test]
    public async Task Cancelled_bookings_are_not_counted()
    {
        using var app = new ApiFactory();
        using var client = Client(app, "9");
        await InsertBooking(app, 1, Utc("2026-12-03T10:00:00Z"), "cancelled");

        var counts = await WeeklyCounts(client);

        Assert.That(counts[1], Is.EqualTo(4));
    }

    [Test]
    public async Task Week_starts_on_monday_in_office_time_zone()
    {
        using var app = new ApiFactory();
        using var client = Client(app, "9");
        // Warsaw (CET, UTC+1): Mon 00:30 counts, Sun 23:30 of the previous week does not.
        await InsertBooking(app, 2, Utc("2026-11-29T23:30:00Z"), "confirmed");
        await InsertBooking(app, 2, Utc("2026-11-29T22:30:00Z"), "confirmed");
        // Lisbon (WET, UTC+0): Mon 00:30 counts, Mon 00:30 of the next week does not.
        await InsertBooking(app, 7, Utc("2026-11-30T00:30:00Z"), "confirmed");
        await InsertBooking(app, 7, Utc("2026-12-07T00:30:00Z"), "confirmed");

        var counts = await WeeklyCounts(client);

        Assert.That(counts[2], Is.EqualTo(5));
        Assert.That(counts[7], Is.EqualTo(1));
    }

    [Test]
    public async Task Week_with_dst_change_ends_at_monday_midnight_local_time()
    {
        using var app = new ApiFactory();
        using var client = Client(app, "9");
        await WeeklyCounts(client); // starts the host and seeds data with the default clock
        // DST starts in Warsaw on Sunday 2027-03-28; the week ends on Monday 00:00 CEST = 22:00 UTC.
        app.Clock.SetUtcNow(Utc("2027-03-24T09:00:00Z"));
        await InsertBooking(app, 1, Utc("2027-03-24T10:00:00Z"), "confirmed");
        await InsertBooking(app, 1, Utc("2027-03-28T22:30:00Z"), "confirmed");

        var counts = await WeeklyCounts(client);

        Assert.That(counts[1], Is.EqualTo(1));
    }

    [Test]
    public async Task Office_manager_sees_only_own_office()
    {
        using var app = new ApiFactory();
        using var client = Client(app, "7");

        var rooms = await client.GetFromJsonAsync<JsonElement[]>("/admin/rooms");
        using var otherOffice = await client.GetAsync("/admin/rooms?officeId=2");

        Assert.That(rooms!.Select(r => r.GetProperty("office_id").GetInt32()), Is.All.EqualTo(1));
        Assert.That(rooms, Is.Not.Empty);
        Assert.That(otherOffice.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
    }

    [Test]
    public async Task Admin_can_filter_by_office()
    {
        using var app = new ApiFactory();
        using var client = Client(app, "9");

        var rooms = await client.GetFromJsonAsync<JsonElement[]>("/admin/rooms?officeId=2");

        Assert.That(rooms!.Select(r => r.GetProperty("id").GetInt32()), Is.EqualTo(new[] { 7, 8, 9 }));
    }

    [Test]
    public async Task Anonymous_request_is_unauthorized()
    {
        using var app = new ApiFactory();
        using var client = app.CreateClient();

        using var response = await client.GetAsync("/admin/rooms");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task Employee_cannot_read_weekly_counts()
    {
        using var app = new ApiFactory();
        using var client = Client(app, "1");

        using var response = await client.GetAsync("/admin/rooms");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
    }

    [Test]
    public async Task Public_room_list_is_unchanged()
    {
        using var app = new ApiFactory();
        using var client = Client(app, "1");

        var rooms = await client.GetFromJsonAsync<JsonElement[]>("/rooms");

        Assert.That(rooms, Is.Not.Empty);
        Assert.That(rooms!.Any(r => r.TryGetProperty("bookings_this_week", out _)), Is.False);
    }

    private static HttpClient Client(ApiFactory app, string userId)
    {
        var client = app.CreateClient();
        client.DefaultRequestHeaders.Add("X-User-Id", userId);
        return client;
    }

    private static async Task<Dictionary<int, int>> WeeklyCounts(HttpClient client)
    {
        var rooms = await client.GetFromJsonAsync<JsonElement[]>("/admin/rooms");
        return rooms!.ToDictionary(
            r => r.GetProperty("id").GetInt32(),
            r => r.GetProperty("bookings_this_week").GetInt32()
        );
    }

    private static DateTime Utc(string value) =>
        DateTimeOffset.Parse(value, System.Globalization.CultureInfo.InvariantCulture).UtcDateTime;

    // Timestamps go in as UTC DateTime parameters, the same way the seed stores them,
    // so the TEXT comparison in SQLite uses one format.
    private static async Task InsertBooking(ApiFactory app, int roomId, DateTime start, string status)
    {
        await using var c = app.Services.GetRequiredService<Db>().Open();
        await c.ExecuteAsync(
            "INSERT INTO bookings(room_id,organizer_id,cost_center_id,title,attendees_count,"
                + "starts_at_utc,ends_at_utc,status,cost_minor,cancellation_fee_minor,"
                + "created_at_utc,cancelled_at_utc) VALUES(@roomId,1,1,'REZ-101 test',1,@start,"
                + "@end,@status,0,0,@created,@cancelled)",
            new
            {
                roomId,
                start,
                end = start.AddHours(1),
                status,
                created = start.AddDays(-2),
                cancelled = status == "cancelled" ? start.AddHours(-1) : (DateTime?)null,
            }
        );
    }
}
