namespace HealthBookingWeb.Models
{
    public class Feedback
    {
        public int FeedbackId { get; set; }
        public int BookingId { get; set; }
        public string Content { get; set; }
        public int Rating { get; set; } // 1 to 5
    }
}
