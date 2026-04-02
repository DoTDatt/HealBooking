namespace HealthBookingWeb.Models
{
    public class Booking
    {
        public int BookingId { get; set; }
        public int UserId { get; set; }
        public int ScheduleId { get; set; }
        public int? TelemedicineConditionId { get; set; }
        public string AppointmentType { get; set; } // Onsite / Telehealth
        public DateTime BookingDate { get; set; }

       

        public Schedule Schedule { get; set; }
        public User User { get; set; }
        public Prescription Prescription { get; set; }  // Navigation property

    }
}
