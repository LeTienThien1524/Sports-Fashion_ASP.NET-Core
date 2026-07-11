using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SportsFashion.Data;
using SportsFashion.Models;

namespace SportsFashion.Controllers
{
    public class ProfileController : Controller
    {
        private readonly SportsFashionContext _context;
        private readonly PasswordHasher<NguoiDung> _passwordHasher;

        public ProfileController(SportsFashionContext context)
        {
            _context = context;
            _passwordHasher = new PasswordHasher<NguoiDung>();
        }

        #region Helpers

        private int? CurrentUserId => HttpContext.Session.GetInt32("MaND");

        private bool IsLoggedIn()
        {
            return CurrentUserId.HasValue;
        }

        #endregion

        // Hiển thị giao diện tổng quan hồ sơ & danh sách đơn hàng
        public async Task<IActionResult> Index(string status = "Tất cả")
        {
            if (!IsLoggedIn())
            {
                return RedirectToAction("Login", "Account");
            }

            var user = await _context.NguoiDungs
                .FirstOrDefaultAsync(x => x.MaND == CurrentUserId);

            if (user == null)
            {
                HttpContext.Session.Clear();
                return RedirectToAction("Login", "Account");
            }

            var ordersQuery = _context.DonHangs
                .Where(x => x.MaND == CurrentUserId);

            // Thực hiện bộ lọc đơn hàng theo trạng thái
            if (!string.IsNullOrEmpty(status) && status != "Tất cả")
            {
                ordersQuery = ordersQuery.Where(x => x.TrangThai == status);
            }

            var orders = await ordersQuery
                .OrderByDescending(x => x.NgayDat)
                .ToListAsync();

            ViewBag.Orders = orders;
            ViewBag.CurrentStatus = status;

            return View(user);
        }

        // Cập nhật thông tin cá nhân (Họ tên, SĐT, Địa chỉ)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Update(NguoiDung model)
        {
            if (!IsLoggedIn())
            {
                return RedirectToAction("Login", "Account");
            }

            var user = await _context.NguoiDungs.FindAsync(CurrentUserId);
            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            // Gán các thông tin được phép sửa đổi
            user.TenND = model.TenND;
            user.SoDienThoai = model.SoDienThoai;
            user.DiaChi = model.DiaChi;

            _context.Update(user);
            await _context.SaveChangesAsync();

            // Cập nhật lại dữ liệu hiển thị trên layout của Session
            HttpContext.Session.SetString("TenND", user.TenND);

            TempData["Success"] = "Cập nhật thông tin tài khoản thành công.";
            return RedirectToAction(nameof(Index));
        }

        // Xem chi tiết một đơn hàng cụ thể
        public async Task<IActionResult> OrderDetails(string id)
        {
            if (!IsLoggedIn())
            {
                return RedirectToAction("Login", "Account");
            }

            if (string.IsNullOrEmpty(id))
            {
                return NotFound();
            }

            var order = await _context.DonHangs
                .Include(x => x.ChiTietDonHangs)
                .ThenInclude(x => x.SanPham)
                .FirstOrDefaultAsync(x => x.MaDH == id && x.MaND == CurrentUserId);

            if (order == null)
            {
                return NotFound();
            }

            return View(order);
        }

        // Thực hiện xử lý đổi mật khẩu tài khoản
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(string currentPassword, string newPassword, string confirmPassword)
        {
            if (!IsLoggedIn())
            {
                return RedirectToAction("Login", "Account");
            }

            var user = await _context.NguoiDungs.FindAsync(CurrentUserId);
            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            // Kiểm tra tính chính xác của mật khẩu cũ đang lưu dưới dạng mã hóa
            var verifyResult = _passwordHasher.VerifyHashedPassword(user, user.MatKhau, currentPassword);
            if (verifyResult == PasswordVerificationResult.Failed)
            {
                TempData["Error"] = "Mật khẩu hiện tại không chính xác.";
                return RedirectToAction(nameof(Index));
            }

            if (newPassword != confirmPassword)
            {
                TempData["Error"] = "Xác nhận mật khẩu mới nhập lại không trùng khớp.";
                return RedirectToAction(nameof(Index));
            }

            if (string.IsNullOrWhiteSpace(newPassword) || newPassword.Length < 6)
            {
                TempData["Error"] = "Độ dài mật khẩu mới tối thiểu phải từ 6 ký tự trở lên.";
                return RedirectToAction(nameof(Index));
            }

            // Mã hóa mật khẩu mới và cập nhật database
            user.MatKhau = _passwordHasher.HashPassword(user, newPassword);
            _context.Update(user);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Thay đổi mật khẩu tài khoản thành công.";
            return RedirectToAction(nameof(Index));
        }

        // Hủy đơn hàng và tự động hoàn trả số lượng lại kho hàng chi tiết
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CancelOrder(string maDH)
        {
            if (!IsLoggedIn())
            {
                return RedirectToAction("Login", "Account");
            }

            var order = await _context.DonHangs
                .Include(x => x.ChiTietDonHangs)
                .FirstOrDefaultAsync(x => x.MaDH == maDH && x.MaND == CurrentUserId);

            if (order == null)
            {
                TempData["Error"] = "Không tìm thấy thông tin đơn hàng yêu cầu.";
                return RedirectToAction(nameof(Index));
            }

            // Chỉ cho phép hủy khi đơn ở trạng thái chờ bốc hàng hoặc chờ cổng trực tuyến xử lý tiền
            if (order.TrangThai != "Chờ xử lý" && order.TrangThai != "Chờ thanh toán")
            {
                TempData["Error"] = "Đơn hàng đã được bàn giao vận chuyển, không thể thực hiện hủy.";
                return RedirectToAction(nameof(Index));
            }

            order.TrangThai = "Đã hủy";

            // Hoàn lại số lượng sản phẩm từng Size về kho tổng ban đầu
            foreach (var detail in order.ChiTietDonHangs)
            {
                var stock = await _context.ChiTietSanPhams
                    .FirstOrDefaultAsync(x => x.MaSP == detail.MaSP && x.Size == detail.Size);

                if (stock != null)
                {
                    stock.SoLuong += detail.SoLuong;
                }
            }

            await _context.SaveChangesAsync();

            TempData["Success"] = $"Đã hủy thành công đơn hàng #{maDH}. Số lượng hàng đã được hoàn kho.";
            return RedirectToAction(nameof(Index));
        }
    }
}