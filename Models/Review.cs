using System;
using System.ComponentModel.DataAnnotations;

namespace NguyenHoangPhuocLoc_Baocao_VongTay.Models
{
    public partial class Review
    {
        [Key]
        public int ReviewId { get; set; }

        public int? ProductId { get; set; }

        public int? UserId { get; set; }

        [Range(1, 5)]
        public int? Rating { get; set; }

        [StringLength(500)]
        public string? Comment { get; set; }

        public DateTime? ReviewDate { get; set; } = DateTime.Now;

        // Navigation properties
        public virtual Product? Product { get; set; }
        public virtual User? User { get; set; }
        public string? AdminReply { get; set; }
    }
}