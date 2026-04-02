using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HealthBookingWeb.Models
{
    public class MedicalRecord
    {
        public int MedicalRecordId { get; set; }

        [Required(ErrorMessage = "BookingId bắt buộc")]
        public int BookingId { get; set; }

        [Required(ErrorMessage = "PatientId bắt buộc")]
        public int PatientId { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập chẩn đoán")]
        public string Diagnosis { get; set; }

        public string? Symptoms { get; set; }

        public string? TreatmentPlan { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập thuốc và liều dùng")]
        public string Medicines { get; set; }

        public string? Notes { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        // Navigation properties
        [ForeignKey("BookingId")]
        public Booking Booking { get; set; }

        [ForeignKey("PatientId")]
        public User Patient { get; set; }

    }
}