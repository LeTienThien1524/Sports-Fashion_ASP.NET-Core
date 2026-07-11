using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SportsFashion.Data;
using SportsFashion.Models;

public class UserManagerController : Controller
{
    private readonly SportsFashionContext _context;

    public UserManagerController(
        SportsFashionContext context)
    {
        _context = context;
    }

    private bool IsAdmin()
    {
        return HttpContext.Session
            .GetString("Quyen") == "Admin";
    }

    // ==========================
    // Danh sách người dùng
    // ==========================
    public async Task<IActionResult> Index(
        string searchString)
    {
        if (!IsAdmin())
            return RedirectToAction(
                "Login",
                "Account");

        var query = _context.NguoiDungs
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(
            searchString))
        {
            query = query.Where(x =>
                x.TenND.Contains(searchString) ||
                x.Email.Contains(searchString) ||
                x.Quyen.Contains(searchString));

            ViewBag.SearchString =
                searchString;
        }

        var users = await query
            .OrderBy(x => x.Quyen)
            .ThenBy(x => x.TenND)
            .ToListAsync();

        return View(users);
    }

    // ==========================
    // Chi tiết người dùng
    // ==========================
    public async Task<IActionResult> Details(
        int id)
    {
        if (!IsAdmin())
            return RedirectToAction(
                "Login",
                "Account");

        var user = await _context.NguoiDungs
            .Include(x => x.DonHangs)
            .FirstOrDefaultAsync(x =>
                x.MaND == id);

        if (user == null)
            return NotFound();

        return View(user);
    }

    // ==========================
    // Chỉnh sửa người dùng
    // ==========================
    [HttpGet]
    public async Task<IActionResult> Edit(
        int id)
    {
        if (!IsAdmin())
            return RedirectToAction(
                "Login",
                "Account");

        var user =
            await _context.NguoiDungs
            .FindAsync(id);

        if (user == null)
            return NotFound();

        ViewBag.QuyenList =
            new List<string>
            {
                "Admin",
                "Khách hàng"
            };

        return View(user);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id,
        NguoiDung model)
    {
        if (!IsAdmin())
            return RedirectToAction(
                "Login",
                "Account");

        if (id != model.MaND)
            return NotFound();

        ModelState.Remove("DonHangs");

        if (!ModelState.IsValid)
        {
            ViewBag.QuyenList =
                new List<string>
                {
                    "Admin",
                    "Khách hàng"
                };

            return View(model);
        }

        var user =
            await _context.NguoiDungs
            .FindAsync(id);

        if (user == null)
            return NotFound();

        // Không cho admin tự hạ quyền chính mình
        int? currentUserId =
            HttpContext.Session
            .GetInt32("MaND");

        if (currentUserId == id &&
            model.Quyen != "Admin")
        {
            TempData["Error"] =
                "Bạn không thể tự hủy quyền Admin của chính mình.";

            return RedirectToAction(
                nameof(Edit),
                new { id });
        }

        bool emailExists =
            await _context.NguoiDungs
            .AnyAsync(x =>
                x.Email == model.Email &&
                x.MaND != id);

        if (emailExists)
        {
            ModelState.AddModelError(
                "Email",
                "Email đã tồn tại.");

            ViewBag.QuyenList =
                new List<string>
                {
                    "Admin",
                    "Khách hàng"
                };

            return View(model);
        }

        user.TenND =
            model.TenND;

        user.Email =
            model.Email;

        user.SoDienThoai =
            model.SoDienThoai;

        user.DiaChi =
            model.DiaChi;

        user.Quyen =
            model.Quyen;

        await _context.SaveChangesAsync();

        TempData["Success"] =
            "Cập nhật người dùng thành công.";

        return RedirectToAction(
            nameof(Index));
    }

    // ==========================
    // Xóa người dùng
    // ==========================
    public async Task<IActionResult> Delete(
        int id)
    {
        if (!IsAdmin())
            return RedirectToAction(
                "Login",
                "Account");

        int? currentUserId =
            HttpContext.Session
            .GetInt32("MaND");

        if (currentUserId == id)
        {
            TempData["Error"] =
                "Không thể xóa tài khoản đang đăng nhập.";

            return RedirectToAction(
                nameof(Index));
        }

        var user =
            await _context.NguoiDungs
            .Include(x => x.DonHangs)
            .FirstOrDefaultAsync(x =>
                x.MaND == id);

        if (user == null)
        {
            TempData["Error"] =
                "Không tìm thấy người dùng.";

            return RedirectToAction(
                nameof(Index));
        }

        if (user.DonHangs.Any())
        {
            TempData["Error"] =
                "Không thể xóa người dùng đã phát sinh đơn hàng.";

            return RedirectToAction(
                nameof(Index));
        }

        _context.NguoiDungs.Remove(user);

        await _context.SaveChangesAsync();

        TempData["Success"] =
            "Xóa người dùng thành công.";

        return RedirectToAction(
            nameof(Index));
    }
}