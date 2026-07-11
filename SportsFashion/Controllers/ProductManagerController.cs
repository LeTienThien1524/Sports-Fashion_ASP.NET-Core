using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SportsFashion.Data;
using SportsFashion.Models;

public class ProductManagerController : Controller
{
    private readonly SportsFashionContext _context;
    private readonly IWebHostEnvironment _environment;

    public ProductManagerController(
        SportsFashionContext context,
        IWebHostEnvironment environment)
    {
        _context = context;
        _environment = environment;
    }

    private bool IsAdmin()
    {
        return HttpContext.Session.GetString("Quyen") == "Admin";
    }

    #region Product

    public async Task<IActionResult> Index(string searchString)
    {
        if (!IsAdmin())
            return RedirectToAction("Login", "Account");

        var query = _context.SanPhams
            .Include(x => x.DanhMuc)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(searchString))
        {
            query = query.Where(x =>
                x.MaSP.Contains(searchString) ||
                x.TenSP.Contains(searchString));

            ViewBag.SearchString = searchString;
        }

        return View(await query
            .OrderByDescending(x => x.MaSP)
            .ToListAsync());
    }

    public async Task<IActionResult> Details(string id)
    {
        if (!IsAdmin())
            return RedirectToAction("Login", "Account");

        if (string.IsNullOrEmpty(id))
            return NotFound();

        var product = await _context.SanPhams
            .Include(x => x.DanhMuc)
            .Include(x => x.ChiTietSanPhams)
            .FirstOrDefaultAsync(x => x.MaSP == id);

        if (product == null)
            return NotFound();

        return View(product);
    }

    [HttpGet]
    public IActionResult Create()
    {
        if (!IsAdmin())
            return RedirectToAction("Login", "Account");

        ViewBag.MaDM = new SelectList(
            _context.DanhMucs,
            "MaDM",
            "TenDM");

        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        SanPham model,
        IFormFile imageFile)
    {
        if (!IsAdmin())
            return RedirectToAction("Login", "Account");

        ModelState.Remove("DanhMuc");
        ModelState.Remove("ChiTietSanPhams");

        if (_context.SanPhams.Any(x => x.MaSP == model.MaSP))
        {
            ModelState.AddModelError(
                "MaSP",
                "Mã sản phẩm đã tồn tại.");
        }

        if (imageFile == null)
        {
            ModelState.AddModelError(
                "HinhAnh",
                "Vui lòng chọn ảnh sản phẩm.");
        }

        if (!ModelState.IsValid)
        {
            ViewBag.MaDM = new SelectList(
                _context.DanhMucs,
                "MaDM",
                "TenDM",
                model.MaDM);

            return View(model);
        }

        string fileName =
            Guid.NewGuid() +
            Path.GetExtension(imageFile.FileName);

        string folder =
            Path.Combine(
                _environment.WebRootPath,
                "image");

        if (!Directory.Exists(folder))
            Directory.CreateDirectory(folder);

        string filePath =
            Path.Combine(folder, fileName);

        using (var stream =
               new FileStream(
                   filePath,
                   FileMode.Create))
        {
            await imageFile.CopyToAsync(stream);
        }

        model.HinhAnh = fileName;

        _context.SanPhams.Add(model);

        await _context.SaveChangesAsync();

        TempData["Success"] =
            "Thêm sản phẩm thành công.";

        return RedirectToAction(
            nameof(Details),
            new { id = model.MaSP });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(string id)
    {
        if (!IsAdmin())
            return RedirectToAction("Login", "Account");

        var product =
            await _context.SanPhams
            .FindAsync(id);

        if (product == null)
            return NotFound();

        ViewBag.MaDM = new SelectList(
            _context.DanhMucs,
            "MaDM",
            "TenDM",
            product.MaDM);

        return View(product);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        string id,
        SanPham model,
        IFormFile imageFile)
    {
        if (!IsAdmin())
            return RedirectToAction("Login", "Account");

        if (id != model.MaSP)
            return NotFound();

        ModelState.Remove("DanhMuc");
        ModelState.Remove("ChiTietSanPhams");

        var product =
            await _context.SanPhams
            .AsNoTracking()
            .FirstOrDefaultAsync(x =>
                x.MaSP == id);

        if (product == null)
            return NotFound();

        if (!ModelState.IsValid)
        {
            ViewBag.MaDM = new SelectList(
                _context.DanhMucs,
                "MaDM",
                "TenDM",
                model.MaDM);

            return View(model);
        }

        if (imageFile != null)
        {
            string fileName =
                Guid.NewGuid() +
                Path.GetExtension(imageFile.FileName);

            string folder =
                Path.Combine(
                    _environment.WebRootPath,
                    "image");

            if (!Directory.Exists(folder))
                Directory.CreateDirectory(folder);

            string filePath =
                Path.Combine(folder, fileName);

            using (var stream =
                   new FileStream(
                       filePath,
                       FileMode.Create))
            {
                await imageFile.CopyToAsync(stream);
            }

            model.HinhAnh = fileName;

            if (!string.IsNullOrEmpty(product.HinhAnh))
            {
                string oldFile =
                    Path.Combine(
                        folder,
                        product.HinhAnh);

                if (System.IO.File.Exists(oldFile))
                    System.IO.File.Delete(oldFile);
            }
        }
        else
        {
            model.HinhAnh =
                product.HinhAnh;
        }

        _context.SanPhams.Update(model);

        await _context.SaveChangesAsync();

        TempData["Success"] =
            "Cập nhật sản phẩm thành công.";

        return RedirectToAction(
            nameof(Details),
            new { id });
    }

    public async Task<IActionResult> Delete(string id)
    {
        if (!IsAdmin())
            return RedirectToAction("Login", "Account");

        var product =
            await _context.SanPhams
            .Include(x => x.ChiTietSanPhams)
            .Include(x => x.ChiTietSanPhams)
            .FirstOrDefaultAsync(x =>
                x.MaSP == id);

        if (product == null)
        {
            TempData["Error"] =
                "Không tìm thấy sản phẩm.";

            return RedirectToAction(
                nameof(Index));
        }

        if (product.ChiTietSanPhams.Any())
        {
            TempData["Error"] =
                "Không thể xóa sản phẩm đã phát sinh đơn hàng.";

            return RedirectToAction(
                nameof(Index));
        }

        _context.ChiTietSanPhams.RemoveRange(
            product.ChiTietSanPhams);

        _context.SanPhams.Remove(product);

        await _context.SaveChangesAsync();

        TempData["Success"] =
            "Xóa sản phẩm thành công.";

        return RedirectToAction(
            nameof(Index));
    }

    #endregion

    #region Product Detail

    [HttpGet]
    public IActionResult AddProductDetail(
        string maSP)
    {
        if (!IsAdmin())
            return RedirectToAction(
                "Login",
                "Account");

        ViewBag.MaSP = maSP;

        return View(
            new ChiTietSanPham
            {
                MaSP = maSP
            });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddProductDetail(
        ChiTietSanPham model)
    {
        if (!IsAdmin())
            return RedirectToAction(
                "Login",
                "Account");

        ModelState.Remove("SanPham");

        bool exists =
            await _context
            .ChiTietSanPhams
            .AnyAsync(x =>
                x.MaSP == model.MaSP &&
                x.Size == model.Size);

        if (exists)
        {
            ModelState.AddModelError(
                "Size",
                "Size đã tồn tại.");
        }

        if (!ModelState.IsValid)
        {
            ViewBag.MaSP = model.MaSP;
            return View(model);
        }

        _context.ChiTietSanPhams.Add(model);

        await _context.SaveChangesAsync();

        TempData["Success"] =
            "Thêm size thành công.";

        return RedirectToAction(
            nameof(Details),
            new
            {
                id = model.MaSP
            });
    }

    [HttpGet]
    public async Task<IActionResult>
        EditProductDetail(
        string maSP,
        string size)
    {
        if (!IsAdmin())
            return RedirectToAction(
                "Login",
                "Account");

        var detail =
            await _context
            .ChiTietSanPhams
            .FirstOrDefaultAsync(x =>
                x.MaSP == maSP &&
                x.Size == size);

        if (detail == null)
            return NotFound();

        return View(detail);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult>
        EditProductDetail(
        string maSP,
        string size,
        int soLuong)
    {
        if (!IsAdmin())
            return RedirectToAction(
                "Login",
                "Account");

        var detail =
            await _context
            .ChiTietSanPhams
            .FirstOrDefaultAsync(x =>
                x.MaSP == maSP &&
                x.Size == size);

        if (detail == null)
            return NotFound();

        detail.SoLuong = soLuong;

        await _context.SaveChangesAsync();

        TempData["Success"] =
            "Cập nhật tồn kho thành công.";

        return RedirectToAction(
            nameof(Details),
            new { id = maSP });
    }

    public async Task<IActionResult>
        DeleteProductDetail(
        string maSP,
        string size)
    {
        if (!IsAdmin())
            return RedirectToAction(
                "Login",
                "Account");

        var detail =
            await _context
            .ChiTietSanPhams
            .FirstOrDefaultAsync(x =>
                x.MaSP == maSP &&
                x.Size == size);

        if (detail == null)
            return NotFound();

        _context.ChiTietSanPhams.Remove(detail);

        await _context.SaveChangesAsync();

        TempData["Success"] =
            "Xóa size thành công.";

        return RedirectToAction(
            nameof(Details),
            new { id = maSP });
    }

    #endregion
}