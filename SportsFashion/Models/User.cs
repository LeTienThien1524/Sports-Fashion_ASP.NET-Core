using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SportsFashion.Models
{
    [Table("NguoiDung")]
    public class NguoiDung
    {
        [Key]
        public int MaND { get; set; }

        [Required]
        [StringLength(100)]
        public string TenND { get; set; }

        [Required]
        [StringLength(100)]
        public string MatKhau { get; set; }

        [Required]
        [StringLength(100)]
        [EmailAddress]
        public string Email { get; set; }

        [StringLength(20)]
        public string? SoDienThoai { get; set; }

        [StringLength(200)]
        public string? DiaChi { get; set; }

        [Required]
        [StringLength(20)]
        public string Quyen { get; set; } = "Khách hàng";

        public virtual ICollection<DonHang> DonHangs { get; set; }
            = new List<DonHang>();
    }
}