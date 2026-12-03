using System.ComponentModel.DataAnnotations;

namespace EventMgmt.API.Models
{
    public enum EventStatus
    {
        Draft,
        Published,
        Cancelled
    }

    public class Event
    {
        public int Id { get; set; }

        [Required]
        [MaxLength(150)]
        public string Title { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        [Required]
        public string Category { get; set; } = "Workshop";

        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }

        [Required]
        public string Venue { get; set; } = string.Empty;

        [Range(1, 10000)]
        public int TotalCapacity { get; set; }

        public int AvailableSeats { get; set; }

        public EventStatus Status { get; set; } = EventStatus.Draft;

        public string OrganiserId { get; set; } = string.Empty;
        public ApplicationUser? Organiser { get; set; }

        public ICollection<Booking> Bookings { get; set; } = new List<Booking>();
    }
}