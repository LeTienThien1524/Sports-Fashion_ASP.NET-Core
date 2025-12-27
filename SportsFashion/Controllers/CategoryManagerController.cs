using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SportsFashion.Data;
using SportsFashion.Models;
using Microsoft.AspNetCore.Mvc.Rendering;

public class CategoryManagerController : Controller
{
    private readonly SportsFashionContext _context;

    public CategoryManagerController(SportsFashionContext context)
    {
        _context = context;
    }

    private bool IsAdmin()
    {
        return HttpContext.Session.GetString("Quyen") == "Admin";
    }

    // Danh sách Danh mục (Index)
    public async Task<IActionResult> Index()
    {
        if (!IsAdmin()) return RedirectToAction("Login", "Account");

        var categories = await _context.DanhMucs.ToListAsync();
        return View(categories);
    }

    // GET: Tạo mới
    public IActionResult Create()
    {
        if (!IsAdmin()) return RedirectToAction("Login", "Account");

        ViewBag.MaDMCha = new SelectList(_context.DanhMucs, "MaDM", "TenDM");
        return View();
    }

    // POST: Tạo mới
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(DanhMuc danhMuc)
    {
        if (!IsAdmin()) return RedirectToAction("Login", "Account");

        ModelState.Remove("SanPhams");

        if (ModelState.IsValid)
        {
            _context.Add(danhMuc);
            await _context.SaveChangesAsync();
            TempData["Success"] = $"Tạo danh mục '{danhMuc.TenDM}' thành công!";
            return RedirectToAction(nameof(Index));
        }

        TempData["Error"] = "Lỗi khi tạo danh mục. Vui lòng kiểm tra dữ liệu.";
        ViewBag.MaDMCha = new SelectList(_context.DanhMucs, "MaDM", "TenDM", danhMuc.MaDMCha);
        return View(danhMuc);
    }

    // GET: Sửa
    public async Task<IActionResult> Edit(string id)
    {
        if (!IsAdmin()) return RedirectToAction("Login", "Account");

        var danhMuc = await _context.DanhMucs.FindAsync(id);
        if (danhMuc == null) return NotFound();

        ViewBag.MaDMCha = new SelectList(_context.DanhMucs, "MaDM", "TenDM", danhMuc.MaDMCha);
        return View(danhMuc);
    }

    // POST: Sửa
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(string id, DanhMuc danhMuc)
    {
        if (!IsAdmin()) return RedirectToAction("Login", "Account");

        if (id != danhMuc.MaDM) return NotFound();

        ModelState.Remove("SanPhams");

        if (ModelState.IsValid)
        {
            try
            {
                _context.Update(danhMuc);
                await _context.SaveChangesAsync();
                TempData["Success"] = $"Cập nhật danh mục '{danhMuc.MaDM}' thành công!";
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!_context.DanhMucs.Any(e => e.MaDM == id)) return NotFound();
                else throw;
            }
            return RedirectToAction(nameof(Index));
        }

        TempData["Error"] = "Lỗi khi cập nhật danh mục. Vui lòng kiểm tra dữ liệu.";
        ViewBag.MaDMCha = new SelectList(_context.DanhMucs, "MaDM", "TenDM", danhMuc.MaDMCha);
        return View(danhMuc);
    }

    // Xóa
    public async Task<IActionResult> Delete(string id)
    {
        if (!IsAdmin()) return RedirectToAction("Login", "Account");

        var danhMuc = await _context.DanhMucs
            .Include(d => d.SanPhams)
            .FirstOrDefaultAsync(m => m.MaDM == id);

        if (danhMuc == null)
        {
            TempData["Error"] = "Không tìm thấy danh mục cần xóa.";
            return RedirectToAction(nameof(Index));
        }

        // Kiểm tra nếu danh mục có sản phẩm, không cho xóa
        if (danhMuc.SanPhams.Count > 0)
        {
            TempData["Error"] = "Không thể xóa vì danh mục này có chứa sản phẩm.";
            return RedirectToAction(nameof(Index));
        }

        _context.DanhMucs.Remove(danhMuc);
        await _context.SaveChangesAsync();
        TempData["Success"] = $"Xóa danh mục '{danhMuc.TenDM}' thành công!";
        return RedirectToAction(nameof(Index));
    }
}