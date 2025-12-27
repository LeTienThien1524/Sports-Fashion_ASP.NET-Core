using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SportsFashion.Models
{
    [Table("ChiTietSanPham")]
    public class ChiTietSanPham
    {
        //[Key]
        //[Column(Order = 1)]
        [StringLength(20)]
        public string MaSP { get; set; }

        //[Key]
        //[Column(Order = 2)]
        [Required]
        [StringLength(10)]
        public string Size { get; set; }

        public int SoLuong { get; set; }

        [ForeignKey("MaSP")]
        public virtual SanPham SanPham { get; set; }
    }
}