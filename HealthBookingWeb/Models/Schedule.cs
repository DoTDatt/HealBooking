using System.ComponentModel.DataAnnotations.Schema;

namespace HealthBookingWeb.Models
{
    public class Schedule
    {
        public int ScheduleId { get; set; }

        [ForeignKey("Doctor")]
        public int DoctorId { get; set; }

        public DateTime Date { get; set; }

        public string TimeSlot { get; set; } // e.g., "08:00 - 09:00"

        public bool IsBooked { get; set; }

        public DoctorProfile Doctor { get; set; }
    }
}
