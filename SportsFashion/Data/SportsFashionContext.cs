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

            // ==========================
            // Composite Key
            // ==========================

            // ChiTietDonHang
            modelBuilder.Entity<ChiTietDonHang>()
                .HasKey(ctdh => new
                {
                    ctdh.MaDH,
                    ctdh.MaSP,
                    ctdh.Size
                });

            // ChiTietGioHang
            modelBuilder.Entity<ChiTietGioHang>()
                .HasKey(ctgh => new
                {
                    ctgh.MaGH,
                    ctgh.MaSP,
                    ctgh.Size
                });

            // ChiTietSanPham
            modelBuilder.Entity<ChiTietSanPham>()
                .HasKey(ctsp => new
                {
                    ctsp.MaSP,
                    ctsp.Size
                });

            // ==========================
            // Decimal Precision
            // ==========================

            modelBuilder.Entity<SanPham>()
                .Property(sp => sp.Gia)
                .HasPrecision(18, 2);

            modelBuilder.Entity<DonHang>()
                .Property(dh => dh.TongTien)
                .HasPrecision(18, 2);

            modelBuilder.Entity<ChiTietDonHang>()
                .Property(ctdh => ctdh.GiaBan)
                .HasPrecision(18, 2);
        }
    }
}