using System.Security.Claims;
using EventMgmt.API.Data;
using EventMgmt.API.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventMgmt.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class EventsController : ControllerBase
    {
        private readonly AppDbContext _context;

        public EventsController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> GetPublishedEvents([FromQuery] string? category)
        {
            var query = _context.Events
                .Include(e => e.Organiser)
                .Where(e => e.Status == EventStatus.Published);

            if (!string.IsNullOrWhiteSpace(category))
                query = query.Where(e => e.Category == category);

            var events = await query.OrderBy(e => e.StartDate).Select(e => new
            {
                e.Id,
                e.Title,
                e.Description,
                e.Category,
                e.StartDate,
                e.EndDate,
                e.Venue,
                e.TotalCapacity,
                e.AvailableSeats,
                Status = e.Status.ToString(),
                OrganiserName = e.Organiser != null ? e.Organiser.FullName : "XYZ Events"
            }).ToListAsync();

            return Ok(events);
        }

        [HttpGet("manage")]
        [Authorize(Roles = "EventOrganiser,SuperAdmin")]
        public async Task<IActionResult> GetManageEvents()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var isAdmin = User.IsInRole("SuperAdmin");

            var query = _context.Events.AsQueryable();
            if (!isAdmin)
                query = query.Where(e => e.OrganiserId == userId);

            var list = await query.OrderByDescending(e => e.Id).Select(e => new
            {
                e.Id,
                e.Title,
                e.Description,
                e.Category,
                e.StartDate,
                e.EndDate,
                e.Venue,
                e.TotalCapacity,
                e.AvailableSeats,
                Status = e.Status.ToString()
            }).ToListAsync();

            return Ok(list);
        }

        [HttpPost]
        [Authorize(Roles = "EventOrganiser,SuperAdmin")]
        public async Task<IActionResult> CreateEvent([FromBody] CreateEventRequest req)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
                return Unauthorized(new { message = "Session expired. Please login again." });

            var newEvent = new Event
            {
                Title = req.Title,
                Description = req.Description ?? string.Empty,
                Category = req.Category,
                Venue = req.Venue,
                StartDate = req.StartDate,
                EndDate = req.EndDate,
                TotalCapacity = req.TotalCapacity,
                AvailableSeats = req.TotalCapacity,
                Status = req.IsDraft ? EventStatus.Draft : EventStatus.Published,
                OrganiserId = userId
            };

            _context.Events.Add(newEvent);
            await _context.SaveChangesAsync();
            return Ok(new { message = req.IsDraft ? "Event saved as Draft!" : "Event created and published!", eventId = newEvent.Id });
        }

        [HttpPut("{id}")]
        [Authorize(Roles = "EventOrganiser,SuperAdmin")]
        public async Task<IActionResult> UpdateEvent(int id, [FromBody] CreateEventRequest req)
        {
            var ev = await _context.Events.FindAsync(id);
            if (ev == null) return NotFound(new { message = "Event not found." });

            int bookedCount = ev.TotalCapacity - ev.AvailableSeats;
            if (req.TotalCapacity < bookedCount)
                return BadRequest(new { message = $"Capacity cannot be less than already booked seats ({bookedCount})." });

            ev.Title = req.Title;
            ev.Description = req.Description ?? string.Empty;
            ev.Category = req.Category;
            ev.Venue = req.Venue;
            ev.StartDate = req.StartDate;
            ev.EndDate = req.EndDate;
            ev.TotalCapacity = req.TotalCapacity;
            ev.AvailableSeats = req.TotalCapacity - bookedCount;

            await _context.SaveChangesAsync();
            return Ok(new { message = "Event updated successfully!" });
        }

        [HttpPut("{id}/publish")]
        [Authorize(Roles = "EventOrganiser,SuperAdmin")]
        public async Task<IActionResult> PublishEvent(int id)
        {
            var ev = await _context.Events.FindAsync(id);
            if (ev == null) return NotFound();

            ev.Status = EventStatus.Published;
            await _context.SaveChangesAsync();
            return Ok(new { message = "Event is now Published!" });
        }

        [HttpDelete("{id}")]
        [Authorize(Roles = "EventOrganiser,SuperAdmin")]
        public async Task<IActionResult> DeleteEvent(int id)
        {
            var ev = await _context.Events.FindAsync(id);
            if (ev == null) return NotFound();

            _context.Events.Remove(ev);
            await _context.SaveChangesAsync();
            return Ok(new { message = "Event deleted." });
        }
    }

    public class CreateEventRequest
    {
        public string Title { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string Category { get; set; } = "Workshop";
        public string Venue { get; set; } = string.Empty;
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public int TotalCapacity { get; set; }
        public bool IsDraft { get; set; } = false;
    }
}
