using System.Collections.Generic;

namespace NguyenHoangPhuocLoc_Baocao_VongTay.Models
{
    public class Category
    {
        public int CategoryId { get; set; }
        public string CategoryName { get; set; } = null!;
        public string? Description { get; set; }

        // Khai báo mối quan hệ: 1 Danh mục có nhiều Sản phẩm
        public virtual ICollection<Product> Products { get; set; } = new List<Product>();
    }
}