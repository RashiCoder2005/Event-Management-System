using EventMgmt.API.Data;
using EventMgmt.API.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventMgmt.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "EventOrganiser,SuperAdmin")]
    public class ReportsController : ControllerBase
    {
        private readonly AppDbContext _context;

        public ReportsController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet("dashboard")]
        public async Task<IActionResult> GetDashboardSummary()
        {
            var totalEvents = await _context.Events.CountAsync();
            var publishedEvents = await _context.Events.CountAsync(e => e.Status == EventStatus.Published);
            var totalConfirmedBookings = await _context.Bookings.CountAsync(b => b.Status == BookingStatus.Confirmed);
            var totalWaitlisted = await _context.Bookings.CountAsync(b => b.Status == BookingStatus.Waitlisted);

            var eventStats = await _context.Events.Select(e => new
            {
                e.Id,
                e.Title,
                e.Category,
                e.TotalCapacity,
                BookedSeats = e.TotalCapacity - e.AvailableSeats,
                e.AvailableSeats,
                OccupancyPercent = e.TotalCapacity > 0
                    ? Math.Round(((double)(e.TotalCapacity - e.AvailableSeats) / e.TotalCapacity) * 100, 1)
                    : 0
            }).ToListAsync();

            return Ok(new
            {
                totalEvents,
                publishedEvents,
                totalConfirmedBookings,
                totalWaitlisted,
                eventStats
            });
        }

        [HttpGet("event/{eventId}/participants")]
        public async Task<IActionResult> GetEventParticipants(int eventId)
        {
            var participants = await _context.Bookings
                .Include(b => b.Participant)
                .Where(b => b.EventId == eventId)
                .Select(b => new
                {
                    b.Id,
                    FullName = b.Participant != null ? b.Participant.FullName : "",
                    Email = b.Participant != null ? b.Participant.Email : "",
                    b.BookingDate,
                    Status = b.Status.ToString()
                })
                .ToListAsync();

            return Ok(participants);
        }
    }
}