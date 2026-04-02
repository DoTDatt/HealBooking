namespace HealthBookingWeb.Models
{
    public class DoctorProfile
    {
        public int DoctorProfileId { get; set; }
        public int UserId { get; set; }
        public int SpecialtyId { get; set; }
        public string Bio { get; set; }
        public int ExperienceYears { get; set; }
        public string? Images { get; set; }  // Đường dẫn ảnh bác sĩ (có thể null)

        public User User { get; set; }
        public Specialty Specialty { get; set; }

        public int ExaminationFee { get; set; }

        public int MedicalFacilityId { get; set; }
        public MedicalFacility MedicalFacility { get; set; }
        


    }
}
