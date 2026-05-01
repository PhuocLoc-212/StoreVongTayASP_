namespace NguyenHoangPhuocLoc_Baocao_VongTay.Models.ViewModels
{
    public class CheckoutVM
    {
        public string FullName { get; set; } = null!;
        public string Phone { get; set; } = null!;
        public string Address { get; set; } = null!;
        public string? Note { get; set; }
        public string PaymentMethod { get; set; } = "COD";
        
        // CÁC TRƯỜNG MỚI CHO MÃ GIẢM GIÁ
        public string? DiscountCode { get; set; }
        public decimal DiscountAmount { get; set; }
        public decimal TotalAmount { get; set; }
        public List<CartItem> CartItems { get; set; } = new List<CartItem>();
    }
}