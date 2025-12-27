using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SportsFashion.Data;
using System.Linq;

public class AdminController : Controller
{
    private readonly SportsFashionContext _context;

    public AdminController(SportsFashionContext context)
    {
        _context = context;
    }

    private bool IsAdmin()
    {
        return HttpContext.Session.GetString("Quyen") == "Admin";
    }

    public async Task<IActionResult> Index()
    {
        if (!IsAdmin()) return RedirectToAction("Login", "Account");

        var completedOrders = _context.DonHangs
            .Where(d => d.TrangThai == "Đã giao");

        var revenue = await completedOrders.SumAsync(d => (decimal?)d.TongTien) ?? 0m;

        var totalOrders = await _context.DonHangs.CountAsync();

        var totalProducts = await _context.SanPhams.CountAsync();

        var totalUsers = await _context.NguoiDungs.CountAsync(u => u.Quyen == "Khách hàng");

        var monthlyRevenueData = await GetMonthlyRevenueData();

        var categorySalesData = await GetCategorySalesData();

        var recentOrders = await _context.DonHangs
            .Include(d => d.NguoiDung)
            .OrderByDescending(d => d.NgayDat)
            .Take(5)
            .ToListAsync();


        ViewBag.Revenue = revenue;
        ViewBag.TotalOrders = totalOrders;
        ViewBag.TotalProducts = totalProducts;
        ViewBag.TotalUsers = totalUsers;

        ViewBag.MonthlyRevenueData = monthlyRevenueData;
        ViewBag.CategorySalesData = categorySalesData;
        ViewBag.RecentOrders = recentOrders;

        return View();
    }

    private async Task<object> GetMonthlyRevenueData()
    {
        var revenueByMonthQuery = _context.DonHangs
            .Where(d => d.TrangThai == "Đã giao")
            .GroupBy(d => new { d.NgayDat.Year, d.NgayDat.Month })
            .Select(g => new
            {
                g.Key.Year,
                g.Key.Month,
                Total = g.Sum(d => d.TongTien)
            })
            .OrderBy(r => r.Year)
            .ThenBy(r => r.Month)
            .AsQueryable();

        var dataList = await revenueByMonthQuery.ToListAsync();

        var formattedData = dataList
            .OrderByDescending(r => r.Year).ThenByDescending(r => r.Month)
            .Take(12)
            .OrderBy(r => r.Year).ThenBy(r => r.Month)
            .Select(r => new
            {
                YearMonth = $"{r.Year}-{r.Month:D2}",
                r.Month,
                r.Year,
                r.Total
            }).ToList();

        return formattedData;
    }

    private async Task<object> GetCategorySalesData()
    {
        var categorySales = await _context.ChiTietDonHangs
            .Include(ct => ct.SanPham)
            .ThenInclude(sp => sp.DanhMuc)
            .GroupBy(ct => ct.SanPham.DanhMuc.TenDM)
            .Select(g => new
            {
                CategoryName = g.Key,
                TotalQuantity = g.Sum(ct => ct.SoLuong)
            })
            .OrderByDescending(x => x.TotalQuantity)
            .ToListAsync();

        return categorySales;
    }
}