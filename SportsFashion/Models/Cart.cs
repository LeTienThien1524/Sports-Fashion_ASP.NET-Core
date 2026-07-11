using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SportsFashion.Models
{
    [Table("GioHang")]
    public class GioHang
    {
        [Key]
        [StringLength(20)]
        public string MaGH { get; set; }

        [Required]
        public int MaND { get; set; }

        public DateTime NgayTao { get; set; } = DateTime.Now;

        [Required]
        [StringLength(20)]
        public string TrangThai { get; set; } = "Chưa đặt hàng";

        public virtual ICollection<ChiTietGioHang> ChiTietGioHangs { get; set; }
            = new List<ChiTietGioHang>();
    }
}