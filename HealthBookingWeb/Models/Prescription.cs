using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HealthBookingWeb.Models
{
    public class Prescription
    {
        public int PrescriptionId { get; set; }

        [Required(ErrorMessage = "BookingId bắt buộc")]
        public int BookingId { get; set; }

        [Required(ErrorMessage = "PatientId bắt buộc")]
        public int PatientId { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập thuốc và liều dùng")]
        public string Medicines { get; set; }

        public string? Notes { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        [ForeignKey("BookingId")]
        public Booking Booking { get; set; }

        [ForeignKey("PatientId")]
        public User Patient { get; set; }
    }
}
