using System.Security.Claims;
using EventMgmt.API.Controllers;
using EventMgmt.API.Data;
using EventMgmt.API.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventMgmt.Tests
{
    public class BookingAndEventTests
    {
        private AppDbContext GetInMemoryDb()
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;
            return new AppDbContext(options);
        }

        private ControllerContext MockUser(string userId, string role = "Participant")
        {
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, userId),
                new Claim(ClaimTypes.Role, role)
            };
            var identity = new ClaimsIdentity(claims, "TestAuth");
            return new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) }
            };
        }

        [Fact]
        public async Task BookSeat_WhenSeatsAvailable_ConfirmsBookingAndDecrementsSeat()
        {
            using var db = GetInMemoryDb();
            db.Events.Add(new Event
            {
                Id = 1,
                Title = "Azure Workshop",
                Category = "Workshop",
                Venue = "Hall A",
                TotalCapacity = 10,
                AvailableSeats = 10,
                Status = EventStatus.Published
            });
            await db.SaveChangesAsync();

            var controller = new BookingsController(db) { ControllerContext = MockUser("user-1") };
            var result = await controller.BookSeat(1);

            Assert.IsType<OkObjectResult>(result);
            var updatedEvent = await db.Events.FindAsync(1);
            Assert.Equal(9, updatedEvent!.AvailableSeats);
        }

        [Fact]
        public async Task BookSeat_WhenEventFull_PlacesUserOnWaitlist()
        {
            using var db = GetInMemoryDb();
            db.Events.Add(new Event
            {
                Id = 2,
                Title = "AI Hackathon",
                Category = "Hackathon",
                Venue = "Lab 1",
                TotalCapacity = 1,
                AvailableSeats = 0,
                Status = EventStatus.Published
            });
            await db.SaveChangesAsync();

            var controller = new BookingsController(db) { ControllerContext = MockUser("user-2") };
            var result = await controller.BookSeat(2);

            Assert.IsType<OkObjectResult>(result);
            var booking = await db.Bookings.FirstAsync();
            Assert.Equal(BookingStatus.Waitlisted, booking.Status);
        }

        [Fact]
        public async Task CancelBooking_PromotesFirstWaitlistedUser()
        {
            using var db = GetInMemoryDb();
            db.Events.Add(new Event
            {
                Id = 3,
                Title = "Tech Conference",
                Category = "Conference",
                Venue = "Auditorium",
                TotalCapacity = 1,
                AvailableSeats = 0,
                Status = EventStatus.Published
            });
            db.Bookings.AddRange(
                new Booking { Id = 10, EventId = 3, ParticipantId = "user-1", Status = BookingStatus.Confirmed, BookingDate = DateTime.UtcNow.AddMinutes(-10) },
                new Booking { Id = 11, EventId = 3, ParticipantId = "user-2", Status = BookingStatus.Waitlisted, BookingDate = DateTime.UtcNow }
            );
            await db.SaveChangesAsync();

            var controller = new BookingsController(db) { ControllerContext = MockUser("user-1") };
            await controller.CancelBooking(10);

            var promotedBooking = await db.Bookings.FindAsync(11);
            Assert.Equal(BookingStatus.Confirmed, promotedBooking!.Status);
        }

        [Fact]
        public async Task BookSeat_DuplicateBooking_ReturnsBadRequest()
        {
            using var db = GetInMemoryDb();
            db.Events.Add(new Event { Id = 4, Title = "Webinar", TotalCapacity = 5, AvailableSeats = 4, Status = EventStatus.Published });
            db.Bookings.Add(new Booking { EventId = 4, ParticipantId = "user-1", Status = BookingStatus.Confirmed });
            await db.SaveChangesAsync();

            var controller = new BookingsController(db) { ControllerContext = MockUser("user-1") };
            var result = await controller.BookSeat(4);
            Assert.IsType<BadRequestObjectResult>(result);
        }
    }
}
