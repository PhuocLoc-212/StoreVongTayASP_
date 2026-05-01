using System.ComponentModel.DataAnnotations;

namespace NguyenHoangPhuocLoc_Baocao_VongTay.Models
{
    public class ProductImage
    {
        [Key]
        public int ImageId { get; set; }
        public int ProductId { get; set; }
        public string ImageUrl { get; set; } = null!;

        public virtual Product Product { get; set; } = null!;
    }
}