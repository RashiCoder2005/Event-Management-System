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
    [Authorize]
    public class BookingsController : ControllerBase
    {
        private readonly AppDbContext _context;

        public BookingsController(AppDbContext context)
        {
            _context = context;
        }

        [HttpPost("{eventId}")]
        public async Task<IActionResult> BookSeat(int eventId)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
                return Unauthorized(new { message = "Please login again." });

            var ev = await _context.Events.FindAsync(eventId);
            if (ev == null || ev.Status != EventStatus.Published)
                return NotFound(new { message = "Event not found or not published." });

            var existing = await _context.Bookings
                .FirstOrDefaultAsync(b => b.EventId == eventId && b.ParticipantId == userId && b.Status != BookingStatus.Cancelled);

            if (existing != null)
                return BadRequest(new { message = $"You already have a {existing.Status} booking for this event!" });

            var booking = new Booking
            {
                EventId = eventId,
                ParticipantId = userId,
                BookingDate = DateTime.UtcNow
            };

            if (ev.AvailableSeats > 0)
            {
                ev.AvailableSeats -= 1;
                booking.Status = BookingStatus.Confirmed;
            }
            else
            {
                booking.Status = BookingStatus.Waitlisted;
            }

            _context.Bookings.Add(booking);
            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = booking.Status == BookingStatus.Confirmed
                    ? "Seat booked and confirmed!"
                    : "Event is full. You have been added to the Waitlist!",
                status = booking.Status.ToString()
            });
        }

        [HttpGet("my")]
        public async Task<IActionResult> GetMyBookings()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var list = await _context.Bookings
                .Include(b => b.Event)
                .Where(b => b.ParticipantId == userId)
                .OrderByDescending(b => b.BookingDate)
                .Select(b => new
                {
                    b.Id,
                    b.EventId,
                    EventTitle = b.Event != null ? b.Event.Title : "",
                    Venue = b.Event != null ? b.Event.Venue : "",
                    StartDate = b.Event != null ? b.Event.StartDate : DateTime.UtcNow,
                    b.BookingDate,
                    Status = b.Status.ToString()
                })
                .ToListAsync();

            return Ok(list);
        }

        [HttpPut("{id}/cancel")]
        public async Task<IActionResult> CancelBooking(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var booking = await _context.Bookings
                .Include(b => b.Event)
                .FirstOrDefaultAsync(b => b.Id == id && b.ParticipantId == userId);

            if (booking == null)
                return NotFound(new { message = "Booking not found." });

            if (booking.Status == BookingStatus.Cancelled)
                return BadRequest(new { message = "Booking is already cancelled." });

            var wasConfirmed = booking.Status == BookingStatus.Confirmed;
            booking.Status = BookingStatus.Cancelled;

            if (wasConfirmed && booking.Event != null)
            {
                var nextWaitlisted = await _context.Bookings
                    .Where(b => b.EventId == booking.EventId && b.Status == BookingStatus.Waitlisted)
                    .OrderBy(b => b.BookingDate)
                    .FirstOrDefaultAsync();

                if (nextWaitlisted != null)
                {
                    nextWaitlisted.Status = BookingStatus.Confirmed;
                }
                else
                {
                    booking.Event.AvailableSeats += 1;
                }
            }

            await _context.SaveChangesAsync();
            return Ok(new { message = "Booking cancelled successfully." });
        }
    }
}
