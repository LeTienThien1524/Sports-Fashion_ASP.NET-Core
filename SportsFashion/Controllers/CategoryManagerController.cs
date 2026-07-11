using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SportsFashion.Data;
using SportsFashion.Models;

public class CategoryManagerController : Controller
{
    private readonly SportsFashionContext _context;

    public CategoryManagerController(
        SportsFashionContext context)
    {
        _context = context;
    }

    private bool IsAdmin()
    {
        return HttpContext.Session
            .GetString("Quyen") == "Admin";
    }

    public async Task<IActionResult> Index(
        string searchString)
    {
        if (!IsAdmin())
            return RedirectToAction(
                "Login",
                "Account");

        var query = _context.DanhMucs
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(
            searchString))
        {
            query = query.Where(x =>
                x.MaDM.Contains(searchString) ||
                x.TenDM.Contains(searchString));

            ViewBag.SearchString =
                searchString;
        }

        return View(
            await query
                .OrderBy(x => x.TenDM)
                .ToListAsync());
    }

    public async Task<IActionResult> Details(
        string id)
    {
        if (!IsAdmin())
            return RedirectToAction(
                "Login",
                "Account");

        if (string.IsNullOrEmpty(id))
            return NotFound();

        var category =
            await _context.DanhMucs
            .Include(x => x.SanPhams)
            .FirstOrDefaultAsync(x =>
                x.MaDM == id);

        if (category == null)
            return NotFound();

        return View(category);
    }

    [HttpGet]
    public IActionResult Create()
    {
        if (!IsAdmin())
            return RedirectToAction(
                "Login",
                "Account");

        ViewBag.MaDMCha =
            new SelectList(
                _context.DanhMucs,
                "MaDM",
                "TenDM");

        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        DanhMuc model)
    {
        if (!IsAdmin())
            return RedirectToAction(
                "Login",
                "Account");

        ModelState.Remove(
            "SanPhams");

        if (await _context.DanhMucs
            .AnyAsync(x =>
                x.MaDM == model.MaDM))
        {
            ModelState.AddModelError(
                "MaDM",
                "Mã danh mục đã tồn tại.");
        }

        if (!ModelState.IsValid)
        {
            ViewBag.MaDMCha =
                new SelectList(
                    _context.DanhMucs,
                    "MaDM",
                    "TenDM",
                    model.MaDMCha);

            return View(model);
        }

        _context.DanhMucs.Add(model);

        await _context.SaveChangesAsync();

        TempData["Success"] =
            "Thêm danh mục thành công.";

        return RedirectToAction(
            nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(
        string id)
    {
        if (!IsAdmin())
            return RedirectToAction(
                "Login",
                "Account");

        var category =
            await _context.DanhMucs
            .FindAsync(id);

        if (category == null)
            return NotFound();

        ViewBag.MaDMCha =
            new SelectList(
                _context.DanhMucs
                    .Where(x =>
                        x.MaDM != id),
                "MaDM",
                "TenDM",
                category.MaDMCha);

        return View(category);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        string id,
        DanhMuc model)
    {
        if (!IsAdmin())
            return RedirectToAction(
                "Login",
                "Account");

        if (id != model.MaDM)
            return NotFound();

        ModelState.Remove(
            "SanPhams");

        if (model.MaDMCha ==
            model.MaDM)
        {
            ModelState.AddModelError(
                "MaDMCha",
                "Danh mục cha không được là chính nó.");
        }

        if (!ModelState.IsValid)
        {
            ViewBag.MaDMCha =
                new SelectList(
                    _context.DanhMucs
                        .Where(x =>
                            x.MaDM != id),
                    "MaDM",
                    "TenDM",
                    model.MaDMCha);

            return View(model);
        }

        _context.Update(model);

        await _context.SaveChangesAsync();

        TempData["Success"] =
            "Cập nhật danh mục thành công.";

        return RedirectToAction(
            nameof(Index));
    }

    public async Task<IActionResult> Delete(
        string id)
    {
        if (!IsAdmin())
            return RedirectToAction(
                "Login",
                "Account");

        var category =
            await _context.DanhMucs
            .Include(x => x.SanPhams)
            .FirstOrDefaultAsync(x =>
                x.MaDM == id);

        if (category == null)
        {
            TempData["Error"] =
                "Không tìm thấy danh mục.";

            return RedirectToAction(
                nameof(Index));
        }

        if (category.SanPhams.Any())
        {
            TempData["Error"] =
                "Không thể xóa danh mục đang chứa sản phẩm.";

            return RedirectToAction(
                nameof(Index));
        }

        bool hasChildren =
            await _context.DanhMucs
            .AnyAsync(x =>
                x.MaDMCha == id);

        if (hasChildren)
        {
            TempData["Error"] =
                "Không thể xóa danh mục đang chứa danh mục con.";

            return RedirectToAction(
                nameof(Index));
        }

        _context.DanhMucs.Remove(
            category);

        await _context.SaveChangesAsync();

        TempData["Success"] =
            "Xóa danh mục thành công.";

        return RedirectToAction(
            nameof(Index));
    }
}