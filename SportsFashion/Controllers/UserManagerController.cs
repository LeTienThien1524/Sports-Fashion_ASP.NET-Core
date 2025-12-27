using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SportsFashion.Data;
using SportsFashion.Models;
using System.Linq;

public class UserManagerController : Controller
{
    private readonly SportsFashionContext _context;

    public UserManagerController(SportsFashionContext context)
    {
        _context = context;
    }

    private bool IsAdmin()
    {
        return HttpContext.Session.GetString("Quyen") == "Admin";
    }

    // 1. Xem danh sách người dùng
    public async Task<IActionResult> Index()
    {
        if (!IsAdmin()) return RedirectToAction("Login", "Account");

        var users = await _context.NguoiDungs.OrderBy(u => u.Quyen).ToListAsync();
        return View(users);
    }

    // 2. KHÔI PHỤC ACTION Details theo yêu cầu
    public async Task<IActionResult> Details(int? id)
    {
        if (!IsAdmin()) return RedirectToAction("Login", "Account");
        if (id == null) return NotFound();

        var user = await _context.NguoiDungs
            .FirstOrDefaultAsync(m => m.MaND == id);

        if (user == null) return NotFound();

        return View(user);
    }

    // 3. GET: Chỉnh sửa thông tin và Quyền
    public async Task<IActionResult> Edit(int? id)
    {
        if (!IsAdmin()) return RedirectToAction("Login", "Account");
        if (id == null) return NotFound();

        var user = await _context.NguoiDungs.FindAsync(id);
        if (user == null) return NotFound();

        ViewBag.QuyenList = new List<string> { "Khách hàng", "Admin" };
        return View(user);
    }

    // 3. POST: Chỉnh sửa thông tin và Quyền
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, NguoiDung user)
    {
        if (!IsAdmin()) return RedirectToAction("Login", "Account");

        if (id != user.MaND) return NotFound();

        ModelState.Remove("DonHangs");

        if (ModelState.IsValid)
        {
            try
            {
                var userToUpdate = await _context.NguoiDungs.FindAsync(id);
                if (userToUpdate == null)
                {
                    TempData["Error"] = "Không tìm thấy người dùng cần cập nhật.";
                    return NotFound();
                }

                userToUpdate.TenND = user.TenND;
                userToUpdate.Email = user.Email;
                userToUpdate.SoDienThoai = user.SoDienThoai;
                userToUpdate.DiaChi = user.DiaChi;
                userToUpdate.Quyen = user.Quyen;

                _context.Update(userToUpdate);
                await _context.SaveChangesAsync();
                TempData["Success"] = $"Cập nhật người dùng '{user.TenND}' thành công.";
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!_context.NguoiDungs.Any(e => e.MaND == id)) return NotFound();
                else throw;
            }
            return RedirectToAction(nameof(Index));
        }

        TempData["Error"] = "Lỗi khi cập nhật người dùng. Vui lòng kiểm tra dữ liệu.";
        ViewBag.QuyenList = new List<string> { "Khách hàng", "Admin" };
        return View(user);
    }

    // 4. Xóa người dùng
    public async Task<IActionResult> Delete(int id)
    {
        if (!IsAdmin()) return RedirectToAction("Login", "Account");

        var user = await _context.NguoiDungs
            .Include(u => u.DonHangs)
            .FirstOrDefaultAsync(u => u.MaND == id);

        if (user == null)
        {
            TempData["Error"] = "Không tìm thấy người dùng cần xóa.";
            return RedirectToAction(nameof(Index));
        }

        if (user.DonHangs.Any())
        {
            TempData["Error"] = "Không thể xóa người dùng này vì họ đã có đơn hàng liên kết. Hãy vô hiệu hóa tài khoản thay vì xóa.";
            return RedirectToAction(nameof(Index));
        }

        _context.NguoiDungs.Remove(user);
        await _context.SaveChangesAsync();
        TempData["Success"] = $"Xóa người dùng '{user.TenND}' thành công.";
        return RedirectToAction(nameof(Index));
    }
}