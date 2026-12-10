using System.Text.Json;
using Dapper;
using Rezerwo.Api.Infrastructure;

namespace Rezerwo.Api.Rooms;

public sealed class RoomStatsService(Db db, TimeProvider time)
{
    // The week starts on Monday 00:00 in the office time zone. Both bounds are converted
    // separately, so a week with a DST change is 167 or 169 hours long.
    public (DateTime StartUtc, DateTime EndUtc) CurrentWeekUtc(string timeZoneId)
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
        var localNow = TimeZoneInfo.ConvertTime(time.GetUtcNow(), zone).DateTime;
        var daysSinceMonday = (7 + (int)localNow.DayOfWeek - (int)DayOfWeek.Monday) % 7;
        var localMonday = DateTime.SpecifyKind(
            localNow.Date.AddDays(-daysSinceMonday),
            DateTimeKind.Unspecified
        );
        return (
            TimeZoneInfo.ConvertTimeToUtc(localMonday, zone),
            TimeZoneInfo.ConvertTimeToUtc(localMonday.AddDays(7), zone)
        );
    }

    public async Task<IReadOnlyList<RoomWeeklyStats>> ListWithWeeklyBookings(int? officeId)
    {
        await using var c = db.Open();
        var offices = await c.QueryAsync<OfficeZoneRow>(
            "SELECT id,time_zone FROM offices WHERE (@officeId IS NULL OR id=@officeId) ORDER BY id",
            new { officeId }
        );
        var result = new List<RoomWeeklyStats>();
        foreach (var office in offices)
        {
            var (start, end) = CurrentWeekUtc(office.time_zone);
            var rows = await c.QueryAsync<RoomCountRow>(
                "SELECT r.id,r.office_id,r.name,r.capacity,r.hourly_rate_minor,r.equipment,"
                    + "r.is_active,COUNT(b.id) bookings_this_week FROM rooms r "
                    + "LEFT JOIN bookings b ON b.room_id=r.id AND b.status<>'cancelled' "
                    + "AND b.starts_at_utc >= @start AND b.starts_at_utc < @end "
                    + "WHERE r.office_id=@officeId AND r.is_active=1 "
                    + "GROUP BY r.id ORDER BY r.id",
                new
                {
                    officeId = office.id,
                    start,
                    end,
                }
            );
            result.AddRange(
                rows.Select(r =>
                {
                    var equipment =
                        JsonSerializer.Deserialize<string[]>(r.equipment ?? "[]")
                        ?? Array.Empty<string>();
                    return new RoomWeeklyStats(
                        r.id,
                        r.office_id,
                        r.name,
                        r.capacity,
                        r.hourly_rate_minor,
                        equipment.Length > 0 ? equipment : null,
                        r.is_active != 0,
                        r.bookings_this_week
                    );
                })
            );
        }
        return result;
    }
}

file sealed record OfficeZoneRow(int id, string time_zone);

file sealed record RoomCountRow(
    int id,
    int office_id,
    string name,
    int capacity,
    int hourly_rate_minor,
    string? equipment,
    int is_active,
    int bookings_this_week
);
