namespace HealthBookingWeb.Models
{
    public class VNPayModel
    {
        public string Version { get; set; } = "2.1.0";
        public string TmnCode { get; set; }
        public long Amount { get; set; }
        public string CurrCode { get; set; } = "VND";
        public string TxnRef { get; set; }
        public string OrderInfo { get; set; }
        public string OrderType { get; set; } = "health";
        public string Locale { get; set; } = "vn";
        public string ReturnUrl { get; set; }
        public string CreateDate { get; set; }
        public string IpAddr { get; set; }
    }

}
