using Microsoft.EntityFrameworkCore;
using SportsFashion.Models;

namespace SportsFashion.Data
{
    public class SportsFashionContext : DbContext
    {
        public SportsFashionContext(DbContextOptions<SportsFashionContext> options) : base(options) { }

        public DbSet<NguoiDung> NguoiDungs { get; set; }
        public DbSet<DanhMuc> DanhMucs { get; set; }
        public DbSet<SanPham> SanPhams { get; set; }
        public DbSet<ChiTietSanPham> ChiTietSanPhams { get; set; }
        public DbSet<DonHang> DonHangs { get; set; }
        public DbSet<ChiTietDonHang> ChiTietDonHangs { get; set; }
        public DbSet<GioHang> GioHangs { get; set; }
        public DbSet<ChiTietGioHang> ChiTietGioHangs { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Cấu hình Khóa chính kép sử dụng Fluent API:

            // 1. ChiTietDonHang: Khóa kép (MaDH, MaSP, Size)
            modelBuilder.Entity<ChiTietDonHang>()
                .HasKey(ctdh => new { ctdh.MaDH, ctdh.MaSP, ctdh.Size });

            // 2. ChiTietGioHang: Khóa kép (MaGH, MaSP, Size)
            modelBuilder.Entity<ChiTietGioHang>()
                .HasKey(ctgh => new { ctgh.MaGH, ctgh.MaSP, ctgh.Size });

            // 3. ChiTietSanPham: Khóa kép (MaSP, Size)
            modelBuilder.Entity<ChiTietSanPham>()
                .HasKey(ctsp => new { ctsp.MaSP, ctsp.Size });
        }
    }
}