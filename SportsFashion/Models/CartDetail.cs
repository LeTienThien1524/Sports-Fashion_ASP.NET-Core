using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SportsFashion.Models
{
    [Table("ChiTietGioHang")]
    public class ChiTietGioHang
    {
        //[Key]
        //[Column(Order = 1)]
        [StringLength(20)]
        public string MaGH { get; set; }

        //[Key]
        //[Column(Order = 2)]
        [StringLength(20)]
        public string MaSP { get; set; }

        //[Key]
        //[Column(Order = 3)]
        [StringLength(10)]
        public string Size { get; set; }

        public int SoLuong { get; set; }

        [ForeignKey("MaGH")]
        public virtual GioHang GioHang { get; set; }

        [ForeignKey("MaSP")]
        public virtual SanPham SanPham { get; set; }
    }
}