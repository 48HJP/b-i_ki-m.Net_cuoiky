namespace HairSalonVN.Web.Models.Admin
{
    public class PaymentViewModel
    {
        public Guid Id { get; set; }
        public Guid AppointmentId { get; set; }
        public string BookingCode { get; set; } = string.Empty;
        public string CustomerName { get; set; } = string.Empty;
        public string ServiceName { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public string Method { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public DateTime PaidAt { get; set; }
        public string AmountDisplay => Amount.ToString("N0") + "đ";
        public string MethodLabel => Method switch
        {
            "Cash" => "Tiền mặt",
            "Card" => "Thẻ",
            "Transfer" => "Chuyển khoản",
            "MoMo" => "MoMo",
            _ => Method
        };
    }

    public static class PaymentConstants
    {
        public const string Cash = "Cash";
        public const string Card = "Card";
        public const string Transfer = "Transfer";
        public const string MoMo = "MoMo";

        // MoMo thông tin
        public const string MoMoPhone = "0966985404";
        public const string MoMoName = "Nguyễn Minh Nhật";
    }
}
