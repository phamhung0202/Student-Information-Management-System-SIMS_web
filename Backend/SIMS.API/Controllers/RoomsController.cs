using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SIMS.Application.DTOs;
using SIMS.Core.Entities;
using SIMS.Infrastructure.Data;

namespace SIMS.API.Controllers;

[ApiController]
[Route("api/rooms")]
[Authorize(Roles = "Admin")]
public class RoomsController(SIMSDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<RoomDto>>> GetAll() =>
        Ok(await db.Rooms.AsNoTracking().OrderBy(room => room.RoomName)
            .Select(room => new RoomDto
            {
                Id = room.Id,
                RoomName = room.RoomName,
                Building = room.Building,
                Capacity = room.Capacity,
                IsActive = room.IsActive
            }).ToListAsync());

    [HttpPost]
    public async Task<ActionResult<RoomDto>> Create(SaveRoomDto dto)
    {
        var error = ValidateRoom(dto);
        if (error != null) return BadRequest(new { message = error });
        if (await db.Rooms.AnyAsync(room => room.RoomName == dto.RoomName.Trim()))
            return Conflict(new { message = $"Room '{dto.RoomName}' already exists." });

        var room = new Room
        {
            RoomName = dto.RoomName.Trim(),
            Building = dto.Building.Trim(),
            Capacity = dto.Capacity,
            IsActive = dto.IsActive
        };
        db.Rooms.Add(room);
        await db.SaveChangesAsync();
        return CreatedAtAction(nameof(GetAll), new { id = room.Id }, ToDto(room));
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<RoomDto>> Update(int id, SaveRoomDto dto)
    {
        var room = await db.Rooms.FindAsync(id);
        if (room == null) return NotFound(new { message = "Room was not found." });
        var error = ValidateRoom(dto);
        if (error != null) return BadRequest(new { message = error });
        if (await db.Rooms.AnyAsync(other => other.Id != id && other.RoomName == dto.RoomName.Trim()))
            return Conflict(new { message = $"Room '{dto.RoomName}' already exists." });

        room.RoomName = dto.RoomName.Trim();
        room.Building = dto.Building.Trim();
        room.Capacity = dto.Capacity;
        room.IsActive = dto.IsActive;
        await db.SaveChangesAsync();
        return Ok(ToDto(room));
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var room = await db.Rooms.FindAsync(id);
        if (room == null) return NotFound(new { message = "Room was not found." });
        if (await db.ScheduleSessions.AnyAsync(session => session.RoomId == id))
            return Conflict(new { message = $"Room '{room.RoomName}' cannot be deleted because it is assigned to scheduled sessions." });

        db.Rooms.Remove(room);
        await db.SaveChangesAsync();
        return NoContent();
    }

    private static string? ValidateRoom(SaveRoomDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.RoomName) ||
            !System.Text.RegularExpressions.Regex.IsMatch(dto.RoomName.Trim(), @"^(London|Manchester) \d{2}$"))
            return "Room name must follow the 'London XX' or 'Manchester XX' format.";
        if (dto.Building is not ("London" or "Manchester") ||
            !dto.RoomName.Trim().StartsWith($"{dto.Building} ", StringComparison.Ordinal))
            return "Room name must match its London or Manchester building.";
        if (string.IsNullOrWhiteSpace(dto.Building)) return "Building is required.";
        if (dto.Capacity <= 0) return "Capacity must be greater than zero.";
        return null;
    }

    private static RoomDto ToDto(Room room) => new()
    {
        Id = room.Id,
        RoomName = room.RoomName,
        Building = room.Building,
        Capacity = room.Capacity,
        IsActive = room.IsActive
    };
}
