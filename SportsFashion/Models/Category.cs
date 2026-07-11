using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SportsFashion.Models
{
    [Table("DanhMuc")]
    public class DanhMuc
    {
        [Key]
        [StringLength(20)]
        public string MaDM { get; set; }

        [Required]
        [StringLength(100)]
        public string TenDM { get; set; }

        [StringLength(20)]
        public string? MaDMCha { get; set; }

        public virtual ICollection<SanPham> SanPhams { get; set; }
            = new List<SanPham>();
    }
}