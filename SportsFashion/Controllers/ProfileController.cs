using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SportsFashion.Data;
using SportsFashion.Models;

public class ProfileController : Controller
{
    private readonly SportsFashionContext _context;

    public ProfileController(SportsFashionContext context)
    {
        _context = context;
    }

    // Trang chính: Hiển thị thông tin & Lịch sử đơn hàng
    public async Task<IActionResult> Index(string status)
    {
        status = string.IsNullOrEmpty(status) ? "Tất cả" : status;

        // Lấy MaND từ Session
        var maND = HttpContext.Session.GetInt32("MaND");
        if (maND == null) return RedirectToAction("Login", "Account");

        // Lấy thông tin người dùng
        var user = await _context.NguoiDungs.FindAsync(maND);

        // Query đơn hàng
        var ordersQuery = _context.DonHangs
                                  .Where(d => d.MaND == maND)
                                  .AsQueryable();

        // Filter theo trạng thái
        if (status != "Tất cả")
        {
            ordersQuery = ordersQuery.Where(d => d.TrangThai == status);
        }

        // Lấy danh sách đơn hàng (mới nhất trước)
        var orders = await ordersQuery
                            .OrderByDescending(d => d.NgayDat)
                            .ToListAsync();

        // Truyền dữ liệu sang View
        ViewBag.Orders = orders;
        ViewData["CurrentStatus"] = status;

        return View(user);
    }

    // Cập nhật thông tin cá nhân
    [HttpPost]
    public async Task<IActionResult> Update(NguoiDung model)
    {
        var maND = HttpContext.Session.GetInt32("MaND");
        if (maND == null) return RedirectToAction("Login", "Account");

        var user = await _context.NguoiDungs.FindAsync(maND);
        if (user != null)
        {
            // Chỉ cập nhật các trường cho phép
            user.TenND = model.TenND;
            user.SoDienThoai = model.SoDienThoai;
            user.DiaChi = model.DiaChi;
            // Không cập nhật Email, Mật khẩu, Quyen ở đây để đảm bảo an toàn

            _context.Update(user);
            await _context.SaveChangesAsync();

            // Cập nhật lại Session tên hiển thị
            HttpContext.Session.SetString("TenND", user.TenND);

            TempData["Success"] = "Cập nhật thông tin thành công!";
        }

        return RedirectToAction("Index");
    }

    // Xem chi tiết một đơn hàng cụ thể
    public async Task<IActionResult> OrderDetails(string id)
    {
        var maND = HttpContext.Session.GetInt32("MaND");
        if (maND == null) return RedirectToAction("Login", "Account");

        var order = await _context.DonHangs
            .Include(d => d.ChiTietDonHangs)
            .ThenInclude(ct => ct.SanPham)
            .FirstOrDefaultAsync(d => d.MaDH == id);

        // Bảo mật: Kiểm tra xem đơn hàng này có đúng là của người đang đăng nhập không
        if (order == null || order.MaND != maND)
        {
            return NotFound();
        }

        return View(order);
    }

    [HttpPost]
    public async Task<IActionResult> ChangePassword(string CurrentPassword, string NewPassword, string ConfirmPassword)
    {
        var maND = HttpContext.Session.GetInt32("MaND");
        if (maND == null) return RedirectToAction("Login", "Account");

        var user = await _context.NguoiDungs.FindAsync(maND);

        // Kiểm tra mật khẩu hiện tại
        if (user.MatKhau != CurrentPassword)
        {
            TempData["Error"] = "Mật khẩu hiện tại không đúng!";
            return RedirectToAction("Index");
        }

        // Kiểm tra xác nhận mật khẩu
        if (NewPassword != ConfirmPassword)
        {
            TempData["Error"] = "Mật khẩu mới không khớp!";
            return RedirectToAction("Index");
        }

        // Lưu mật khẩu mới
        user.MatKhau = NewPassword;
        _context.Update(user);
        await _context.SaveChangesAsync();

        TempData["Success"] = "Đổi mật khẩu thành công!";
        return RedirectToAction("Index");
    }

    [HttpPost]
    public async Task<IActionResult> CancelOrder(string MaDH)
    {
        var maND = HttpContext.Session.GetInt32("MaND");
        if (maND == null) return RedirectToAction("Login", "Account");

        var order = await _context.DonHangs.FindAsync(MaDH);
        if (order == null || order.MaND != maND)
        {
            TempData["Error"] = "Không tìm thấy đơn hàng!";
            return RedirectToAction("Index");
        }

        if (order.TrangThai != "Chờ xử lý")
        {
            TempData["Error"] = "Chỉ có thể hủy đơn hàng đang chờ xử lý!";
            return RedirectToAction("Index");
        }

        order.TrangThai = "Đã hủy";
        _context.Update(order);
        await _context.SaveChangesAsync();

        TempData["Success"] = "Hủy đơn hàng thành công!";
        return RedirectToAction("Index");
    }
}