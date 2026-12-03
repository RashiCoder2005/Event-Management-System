namespace EventMgmt.API.Models
{
    public enum BookingStatus
    {
        Confirmed,
        Cancelled,
        Waitlisted
    }

    public class Booking
    {
        public int Id { get; set; }

        public int EventId { get; set; }
        public Event? Event { get; set; }

        public string ParticipantId { get; set; } = string.Empty;
        public ApplicationUser? Participant { get; set; }

        public DateTime BookingDate { get; set; } = DateTime.UtcNow;

        public BookingStatus Status { get; set; } = BookingStatus.Confirmed;
    }
}