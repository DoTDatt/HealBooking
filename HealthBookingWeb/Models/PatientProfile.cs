using HealthBookingWeb.Models;

namespace HealthBookingWeb.Models
{
    public class PatientProfile
    {
        public int PatientProfileId { get; set; }
        public int UserId { get; set; }
        public string Gender { get; set; }
        public DateTime DateOfBirth { get; set; }
        public string Address { get; set; }
        public string PhoneNumber { get; set; }
        public string? MedicalHistory { get; set; }

        public User User { get; set; }  // navigation
    }
}
