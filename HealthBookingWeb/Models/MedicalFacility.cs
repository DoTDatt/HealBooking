namespace HealthBookingWeb.Models
{
    public class MedicalFacility
    {
        public int MedicalFacilityId { get; set; }
        public string Name { get; set; }                 // Tên cơ sở
        public string Address { get; set; }              // Địa chỉ
        public string? Description { get; set; }         // Giới thiệu
        public string? LogoUrl { get; set; }             // Đường dẫn logo hoặc ảnh đại diện
        public string? Phone { get; set; }
        // Số điện thoại liên hệ
        public ICollection<DoctorProfile> DoctorProfiles { get; set; } = new List<DoctorProfile>();

    }

}
