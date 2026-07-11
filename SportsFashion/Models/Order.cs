using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SportsFashion.Models
{
    [Table("DonHang")]
    public class DonHang
    {
        [Key]
        [StringLength(20)]
        public string MaDH { get; set; }

        [Required]
        public int MaND { get; set; }

        public DateTime NgayDat { get; set; } = DateTime.Now;

        [Required]
        [StringLength(20)]
        public string TrangThai { get; set; } = "Chờ xử lý";

        public decimal TongTien { get; set; }

        [Required]
        [StringLength(100)]
        public string TenNguoiNhan { get; set; }

        [Required]
        [StringLength(20)]
        public string SoDienThoai { get; set; }

        [Required]
        [StringLength(200)]
        public string DiaChiGiaoHang { get; set; }

        [Required]
        [StringLength(50)]
        public string PhuongThucTT { get; set; }

        // =========================
        // Thêm cho VNPay
        // =========================
        [StringLength(100)]
        public string? MaGiaoDich { get; set; }

        public DateTime? NgayThanhToan { get; set; }

        [ForeignKey("MaND")]
        public virtual NguoiDung NguoiDung { get; set; }

        public virtual ICollection<ChiTietDonHang> ChiTietDonHangs { get; set; }
            = new List<ChiTietDonHang>();
    }
}