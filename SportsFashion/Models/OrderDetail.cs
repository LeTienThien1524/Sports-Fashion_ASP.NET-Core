using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SportsFashion.Models
{
    [Table("ChiTietDonHang")]
    public class ChiTietDonHang
    {
        //[Key]
        //[Column(Order = 1)]
        [StringLength(20)]
        public string MaDH { get; set; }

        //[Key]
        //[Column(Order = 2)]
        [StringLength(20)]
        public string MaSP { get; set; }

        //[Key]
        //[Column(Order = 3)]
        [StringLength(10)]
        public string Size { get; set; }

        public int SoLuong { get; set; }

        public decimal GiaBan { get; set; }

        [ForeignKey("MaDH")]
        public virtual DonHang DonHang { get; set; }

        [ForeignKey("MaSP")]
        public virtual SanPham SanPham { get; set; }
    }
}