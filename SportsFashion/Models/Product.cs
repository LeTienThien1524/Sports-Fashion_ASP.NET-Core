using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SportsFashion.Models
{
    [Table("SanPham")]
    public class SanPham
    {
        [Key]
        [StringLength(20)]
        public string MaSP { get; set; }

        [Required]
        [StringLength(100)]
        public string TenSP { get; set; }

        public decimal Gia { get; set; }

        public string? MoTa { get; set; }

        [StringLength(200)]
        public string? HinhAnh { get; set; }

        [Required]
        [StringLength(20)]
        public string MaDM { get; set; }

        [ForeignKey("MaDM")]
        public virtual DanhMuc DanhMuc { get; set; }

        public virtual ICollection<ChiTietSanPham> ChiTietSanPhams { get; set; }
            = new List<ChiTietSanPham>();
    }
}