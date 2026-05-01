using System;
using System.Collections.Generic;

namespace NguyenHoangPhuocLoc_Baocao_VongTay.Models
{
    public partial class Product
    {
        public int ProductId { get; set; }
        
        // --- 2 DÒNG MỚI THÊM CHO DANH MỤC ---
        public int? CategoryId { get; set; }
        public virtual Category? Category { get; set; }
        // ------------------------------------

        public string ProductName { get; set; } = null!;
        public string? Description { get; set; }
        public decimal Price { get; set; }
        public string? ImageUrl { get; set; }
        public int StockQuantity { get; set; }
        public DateTime? CreatedAt { get; set; }

        public virtual ICollection<ProductImage> ProductImages { get; set; } = new List<ProductImage>();
        public virtual ICollection<OrderDetail> OrderDetails { get; set; } = new List<OrderDetail>();
        public virtual ICollection<Review> Reviews { get; set; } = new List<Review>();
    }
}