    namespace HealthBookingWeb.Models
    {
        public class Payment
        {
            public int PaymentId { get; set; }
            public int BookingId { get; set; }
            public string Method { get; set; } // e.g., VNPay, Cash
            public bool IsPaid { get; set; }

        public int Amount { get; set; } // tiền đã thanh toán

    }
}
