using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SportsFashion.Data;
using SportsFashion.Models;

public class OrderManagerController : Controller
{
    private readonly SportsFashionContext _context;

    public OrderManagerController(
        SportsFashionContext context)
    {
        _context = context;
    }

    private bool IsAdmin()
    {
        return HttpContext.Session
            .GetString("Quyen") == "Admin";
    }

    private readonly List<string> ValidStatuses =
    [
        "Chờ xử lý",
        "Đang giao",
        "Đã giao",
        "Đã hủy"
    ];

    // =============================
    // Danh sách đơn hàng
    // =============================
    public async Task<IActionResult> Index(
        string status)
    {
        if (!IsAdmin())
            return RedirectToAction(
                "Login",
                "Account");

        var query = _context.DonHangs
            .Include(x => x.NguoiDung)
            .AsQueryable();

        if (!string.IsNullOrEmpty(status))
        {
            query = query.Where(x =>
                x.TrangThai == status);

            ViewBag.CurrentStatus =
                status;
        }

        var orders = await query
            .OrderByDescending(x => x.NgayDat)
            .ToListAsync();

        return View(orders);
    }

    // =============================
    // Chi tiết đơn hàng
    // =============================
    public async Task<IActionResult> Details(
        string id)
    {
        if (!IsAdmin())
            return RedirectToAction(
                "Login",
                "Account");

        if (string.IsNullOrEmpty(id))
            return NotFound();

        var order = await _context.DonHangs
            .Include(x => x.NguoiDung)
            .Include(x => x.ChiTietDonHangs)
            .ThenInclude(x => x.SanPham)
            .FirstOrDefaultAsync(x =>
                x.MaDH == id);

        if (order == null)
            return NotFound();

        ViewBag.ValidStatuses =
            ValidStatuses;

        return View(order);
    }

    // =============================
    // Cập nhật trạng thái đơn hàng
    // =============================
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult>
        UpdateStatus(
        string id,
        string trangThai)
    {
        if (!IsAdmin())
            return RedirectToAction(
                "Login",
                "Account");

        var order = await _context.DonHangs
            .Include(x => x.ChiTietDonHangs)
            .FirstOrDefaultAsync(x =>
                x.MaDH == id);

        if (order == null)
        {
            TempData["Error"] =
                "Không tìm thấy đơn hàng.";

            return RedirectToAction(
                nameof(Index));
        }

        if (!ValidStatuses.Contains(
            trangThai))
        {
            TempData["Error"] =
                "Trạng thái không hợp lệ.";

            return RedirectToAction(
                nameof(Details),
                new { id });
        }

        string oldStatus =
            order.TrangThai;

        // Không cho sửa đơn đã hoàn thành
        if (oldStatus == "Đã giao")
        {
            TempData["Error"] =
                "Không thể thay đổi đơn hàng đã giao.";

            return RedirectToAction(
                nameof(Details),
                new { id });
        }

        // Không cho sửa đơn đã hủy
        if (oldStatus == "Đã hủy")
        {
            TempData["Error"] =
                "Không thể thay đổi đơn hàng đã hủy.";

            return RedirectToAction(
                nameof(Details),
                new { id });
        }

        // Trừ kho khi bắt đầu giao hàng
        if (oldStatus == "Chờ xử lý" &&
            trangThai == "Đang giao")
        {
            bool success =
                await DeductStock(order);

            if (!success)
            {
                TempData["Error"] =
                    "Sản phẩm trong kho không đủ.";

                return RedirectToAction(
                    nameof(Details),
                    new { id });
            }
        }

        // Hoàn kho nếu hủy sau khi đã giao vận
        if (oldStatus == "Đang giao" &&
            trangThai == "Đã hủy")
        {
            await RestoreStock(order);
        }

        order.TrangThai =
            trangThai;

        await _context.SaveChangesAsync();

        TempData["Success"] =
            "Cập nhật trạng thái thành công.";

        return RedirectToAction(
            nameof(Details),
            new { id });
    }

    // =============================
    // Trừ tồn kho
    // =============================
    private async Task<bool> DeductStock(
        DonHang order)
    {
        foreach (var item in order
            .ChiTietDonHangs)
        {
            var stock =
                await _context
                .ChiTietSanPhams
                .FirstOrDefaultAsync(x =>
                    x.MaSP == item.MaSP &&
                    x.Size == item.Size);

            if (stock == null)
                return false;

            if (stock.SoLuong <
                item.SoLuong)
            {
                return false;
            }
        }

        foreach (var item in order
            .ChiTietDonHangs)
        {
            var stock =
                await _context
                .ChiTietSanPhams
                .FirstOrDefaultAsync(x =>
                    x.MaSP == item.MaSP &&
                    x.Size == item.Size);

            stock.SoLuong -=
                item.SoLuong;
        }

        return true;
    }

    // =============================
    // Hoàn tồn kho
    // =============================
    private async Task RestoreStock(
        DonHang order)
    {
        foreach (var item in order
            .ChiTietDonHangs)
        {
            var stock =
                await _context
                .ChiTietSanPhams
                .FirstOrDefaultAsync(x =>
                    x.MaSP == item.MaSP &&
                    x.Size == item.Size);

            if (stock != null)
            {
                stock.SoLuong +=
                    item.SoLuong;
            }
        }
    }
}