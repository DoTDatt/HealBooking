using Microsoft.EntityFrameworkCore;
using HealthBookingWeb.Models;

namespace HealthBookingWeb.Data
{
    public class HealthBookingDbContext : DbContext
    {
        public HealthBookingDbContext(DbContextOptions<HealthBookingDbContext> options) : base(options) { }

        public DbSet<User> Users { get; set; }
        public DbSet<Specialty> Specialties { get; set; }
        public DbSet<DoctorProfile> DoctorProfiles { get; set; }
        public DbSet<TelemedicineCondition> TelemedicineConditions { get; set; }
        public DbSet<Schedule> Schedules { get; set; }
        public DbSet<Booking> Bookings { get; set; }
        public DbSet<Payment> Payments { get; set; }
        public DbSet<Feedback> Feedbacks { get; set; }
        public DbSet<MedicalFacility> MedicalFacilities { get; set; }
        public DbSet<Article> Articles { get; set; }
        public DbSet<PatientProfile> PatientProfiles { get; set; }
       
        public DbSet<MedicalRecord> MedicalRecords { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Schedule>()
                .HasOne(s => s.Doctor)
                .WithMany()
                .HasForeignKey(s => s.DoctorId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Specialty>().HasData(
                new Specialty { SpecialtyId = 1, Name = "Tim mạch" },
                new Specialty { SpecialtyId = 2, Name = "Nội tiết" },
                new Specialty { SpecialtyId = 3, Name = "Tai Mũi Họng" }
            );

            modelBuilder.Entity<MedicalFacility>().HasData(
                new MedicalFacility
                {
                    MedicalFacilityId = 1,
                    Name = "Bệnh viện Hữu nghị Việt Đức",
                    Address = "Hà Nội",
                    Description = "Cơ sở y tế tuyến trung ương.",
                    LogoUrl = "/images/vietduc.png",
                    Phone = "024-3825-3531"
                },
                new MedicalFacility
                {
                    MedicalFacilityId = 2,
                    Name = "Bệnh viện Chợ Rẫy",
                    Address = "TP.HCM",
                    LogoUrl = "/images/BV-Cho-Ray.jpg"
                }
            );

            modelBuilder.Entity<User>().HasData(
                new User
                {
                    UserId = 1,
                    FullName = "BS. Nguyễn Văn A",
                    Email = "a@example.com",
                    Password = "123",
                    Role = "Doctor"
                },
                new User
                {
                    UserId = 2,
                    FullName = "BS. Trần Thị B",
                    Email = "b@example.com",
                    Password = "456",
                    Role = "Doctor"
                }
            );

            modelBuilder.Entity<DoctorProfile>().HasData(
                new DoctorProfile
                {
                    DoctorProfileId = 1,
                    UserId = 1,
                    SpecialtyId = 1,
                    MedicalFacilityId = 1,
                    Bio = "Bác sĩ Tim mạch 15 năm kinh nghiệm",
                    ExperienceYears = 15,
                    Images = "/images/1.jpg"
                },
                new DoctorProfile
                {
                    DoctorProfileId = 2,
                    UserId = 2,
                    SpecialtyId = 2,
                    MedicalFacilityId = 2,
                    Bio = "Bác sĩ Nội tiết chuyên sâu bệnh lý chuyển hóa",
                    ExperienceYears = 12,
                    Images = "/images/2.jpg"
                }
            );

       ;
        }
    }
}
