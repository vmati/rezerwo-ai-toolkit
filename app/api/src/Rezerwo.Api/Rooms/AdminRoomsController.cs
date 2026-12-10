using System.Text.Json;
using Dapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Rezerwo.Api.Infrastructure;

namespace Rezerwo.Api.Rooms;

[ApiController, Authorize(Roles = "office_manager,admin"), Route("admin/rooms")]
public sealed class AdminRoomsController(Db db, RoomStatsService stats) : ControllerBase
{
    // Active rooms with the number of bookings in the current week (REZ-101).
    // An office manager sees only rooms of their own office; an admin sees all offices.
    [HttpGet]
    public async Task<IActionResult> List([FromQuery] int? officeId)
    {
        if (!User.IsInRole("admin"))
        {
            if (!int.TryParse(User.FindFirst("office_id")?.Value, out var ownOffice))
                return Forbid();
            if (officeId is not null && officeId != ownOffice)
                return Forbid();
            officeId = ownOffice;
        }
        return Ok(await stats.ListWithWeeklyBookings(officeId));
    }

    [HttpPost]
    public async Task<IActionResult> Create(RoomRequest request)
    {
        if (!AllowedOffice(request.officeId))
            return Forbid();
        await using var c = db.Open();
        var id = await c.ExecuteScalarAsync<long>(
            "INSERT INTO rooms(office_id,name,capacity,hourly_rate_minor,equipment,is_active) "
                + "VALUES(@officeId,@name,@capacity,@hourlyRateMinor,@equipment,1); "
                + "SELECT last_insert_rowid()",
            new
            {
                request.officeId,
                request.name,
                request.capacity,
                request.hourlyRateMinor,
                equipment = JsonSerializer.Serialize(request.equipment ?? []),
            }
        );
        return Ok(new { id });
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, RoomRequest request)
    {
        if (!AllowedOffice(request.officeId))
            return Forbid();
        await using var c = db.Open();
        if (
            !User.IsInRole("admin")
            && await c.ExecuteScalarAsync<long>(
                "SELECT COUNT(*) FROM rooms WHERE id=@id AND office_id=@office",
                new { id, office = request.officeId }
            ) == 0
        )
            return Forbid();
        var n = await c.ExecuteAsync(
            "UPDATE rooms SET office_id=@officeId,name=@name,capacity=@capacity,"
                + "hourly_rate_minor=@hourlyRateMinor,equipment=@equipment WHERE id=@id",
            new
            {
                request.officeId,
                request.name,
                request.capacity,
                request.hourlyRateMinor,
                equipment = JsonSerializer.Serialize(request.equipment ?? []),
                id,
            }
        );
        return n == 0 ? NotFound() : NoContent();
    }

    private bool AllowedOffice(int officeId) =>
        User.IsInRole("admin")
        || int.TryParse(User.FindFirst("office_id")?.Value, out var ownOffice)
            && ownOffice == officeId;
}
