using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SportsFashion.Data;
using SportsFashion.Models;

public class ProductManagerController : Controller
{
    private readonly SportsFashionContext _context;
    private readonly IWebHostEnvironment _environment;

    public ProductManagerController(SportsFashionContext context, IWebHostEnvironment environment)
    {
        _context = context;
        _environment = environment;
    }

    private bool IsAdmin()
    {
        return HttpContext.Session.GetString("Quyen") == "Admin";
    }

    // Hiển thị danh sách sản phẩm
    public async Task<IActionResult> Index(string searchString)
    {
        if (!IsAdmin()) return RedirectToAction("Login", "Account");

        var productsQuery = _context.SanPhams.Include(p => p.DanhMuc).AsQueryable();

        if (!String.IsNullOrEmpty(searchString))
        {
            productsQuery = productsQuery.Where(p =>
                p.TenSP.Contains(searchString) ||
                p.MaSP.Contains(searchString)
            );
            ViewData["CurrentFilter"] = searchString;
        }

        var products = await productsQuery.ToListAsync();
        return View(products);
    }

    // GET: Chi tiết Sản phẩm & Tồn kho
    public async Task<IActionResult> Details(string id)
    {
        if (!IsAdmin()) return RedirectToAction("Login", "Account");

        var sanPham = await _context.SanPhams
            .Include(s => s.DanhMuc)
            .Include(s => s.ChiTietSanPhams)
            .FirstOrDefaultAsync(m => m.MaSP == id);

        if (sanPham == null) return NotFound();

        return View(sanPham);
    }

    // GET: Tạo mới Sản phẩm
    public IActionResult Create()
    {
        if (!IsAdmin()) return RedirectToAction("Login", "Account");

        ViewBag.MaDM = new SelectList(_context.DanhMucs, "MaDM", "TenDM");
        return View();
    }

    // POST: Tạo mới Sản phẩm
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(SanPham sanPham, IFormFile imageFile)
    {
        if (!IsAdmin()) return RedirectToAction("Login", "Account");

        ModelState.Remove("DanhMuc");
        ModelState.Remove("ChiTietSanPhams");

        if (_context.SanPhams.Any(p => p.MaSP == sanPham.MaSP))
        {
            ModelState.AddModelError("MaSP", "Mã sản phẩm này đã tồn tại.");
        }
        // Kiểm tra file ảnh (bắt buộc)
        if (imageFile == null)
        {
            ModelState.AddModelError("HinhAnh", "Vui lòng chọn hình ảnh cho sản phẩm.");
        }


        if (ModelState.IsValid)
        {
            // Xử lý upload ảnh
            if (imageFile != null)
            {
                string fileName = Guid.NewGuid().ToString() + Path.GetExtension(imageFile.FileName);
                string uploadPath = Path.Combine(_environment.WebRootPath, "image");

                if (!Directory.Exists(uploadPath)) Directory.CreateDirectory(uploadPath);

                string filePath = Path.Combine(uploadPath, fileName);
                using (var fileStream = new FileStream(filePath, FileMode.Create))
                {
                    await imageFile.CopyToAsync(fileStream);
                }
                sanPham.HinhAnh = fileName;
            }

            _context.Add(sanPham);
            await _context.SaveChangesAsync();
            TempData["Success"] = $"Tạo sản phẩm '{sanPham.TenSP}' thành công! Vui lòng thêm Size/Tồn kho.";
            return RedirectToAction(nameof(Details), new { id = sanPham.MaSP });
        }

        TempData["Error"] = "Lỗi khi tạo sản phẩm. Vui lòng kiểm tra dữ liệu và hình ảnh.";
        ViewBag.MaDM = new SelectList(_context.DanhMucs, "MaDM", "TenDM", sanPham.MaDM);
        return View(sanPham);
    }

    // GET: Sửa Sản phẩm
    public async Task<IActionResult> Edit(string id)
    {
        if (!IsAdmin()) return RedirectToAction("Login", "Account");

        var sanPham = await _context.SanPhams.FindAsync(id);
        if (sanPham == null) return NotFound();

        ViewBag.MaDM = new SelectList(_context.DanhMucs, "MaDM", "TenDM", sanPham.MaDM);
        return View(sanPham);
    }

    // POST: Sửa Sản phẩm
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(string id, SanPham sanPham, IFormFile imageFile)
    {
        if (!IsAdmin()) return RedirectToAction("Login", "Account");

        if (id != sanPham.MaSP) return NotFound();

        ModelState.Remove("DanhMuc");
        ModelState.Remove("ChiTietSanPhams");

        if (ModelState.IsValid)
        {
            var productToUpdate = await _context.SanPhams.AsNoTracking().FirstOrDefaultAsync(p => p.MaSP == id);
            if (productToUpdate == null)
            {
                TempData["Error"] = "Không tìm thấy sản phẩm cần cập nhật.";
                return NotFound();
            }

            // Xử lý upload ảnh mới
            if (imageFile != null)
            {
                string fileName = Guid.NewGuid().ToString() + Path.GetExtension(imageFile.FileName);
                string uploadPath = Path.Combine(_environment.WebRootPath, "image");
                string filePath = Path.Combine(uploadPath, fileName);

                using (var fileStream = new FileStream(filePath, FileMode.Create))
                {
                    await imageFile.CopyToAsync(fileStream);
                }
                sanPham.HinhAnh = fileName;
            }
            else
            {
                // Giữ lại tên ảnh cũ nếu không upload ảnh mới
                sanPham.HinhAnh = productToUpdate.HinhAnh;
            }

            try
            {
                sanPham.MaSP = id;
                _context.Update(sanPham);
                await _context.SaveChangesAsync();
                TempData["Success"] = $"Cập nhật sản phẩm '{sanPham.TenSP}' thành công!";
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!SanPhamExists(sanPham.MaSP)) return NotFound();
                else throw;
            }
            return RedirectToAction(nameof(Details), new { id = id });
        }

        TempData["Error"] = "Lỗi khi cập nhật sản phẩm. Vui lòng kiểm tra dữ liệu.";
        ViewBag.MaDM = new SelectList(_context.DanhMucs, "MaDM", "TenDM", sanPham.MaDM);
        return View(sanPham);
    }

    // Xóa sản phẩm
    public async Task<IActionResult> Delete(string id)
    {
        if (!IsAdmin()) return RedirectToAction("Login", "Account");

        var sanPham = await _context.SanPhams
            .Include(p => p.ChiTietSanPhams)
            .FirstOrDefaultAsync(p => p.MaSP == id);

        if (sanPham != null)
        {
            _context.SanPhams.Remove(sanPham);
            await _context.SaveChangesAsync();
            TempData["Success"] = $"Xóa sản phẩm '{sanPham.TenSP}' thành công.";
        }
        else
        {
            TempData["Error"] = "Không tìm thấy sản phẩm cần xóa.";
        }
        return RedirectToAction(nameof(Index));
    }

    private bool SanPhamExists(string id)
    {
        return _context.SanPhams.Any(e => e.MaSP == id);
    }

    // ========================================================
    // QUẢN LÝ CHI TIẾT SẢN PHẨM (SIZE & SỐ LƯỢNG)
    // ========================================================

    // GET: Thêm mới size/tồn kho
    public IActionResult AddProductDetail(string maSP)
    {
        if (!IsAdmin()) return RedirectToAction("Login", "Account");
        ViewBag.MaSP = maSP;
        return View(new ChiTietSanPham { MaSP = maSP });
    }

    // POST: Thêm mới size/tồn kho
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddProductDetail(ChiTietSanPham chiTietSanPham)
    {
        if (!IsAdmin()) return RedirectToAction("Login", "Account");

        ModelState.Remove("SanPham");

        if (_context.ChiTietSanPhams.Any(ct => ct.MaSP == chiTietSanPham.MaSP && ct.Size == chiTietSanPham.Size))
        {
            ModelState.AddModelError("Size", "Kích cỡ này đã tồn tại cho sản phẩm này.");
        }

        if (ModelState.IsValid)
        {
            _context.Add(chiTietSanPham);
            await _context.SaveChangesAsync();
            TempData["Success"] = $"Thêm Size {chiTietSanPham.Size} với số lượng {chiTietSanPham.SoLuong} thành công.";
            return RedirectToAction(nameof(Details), new { id = chiTietSanPham.MaSP });
        }

        TempData["Error"] = "Lỗi khi thêm Size. Vui lòng kiểm tra Size không trùng lặp và Số lượng.";
        ViewBag.MaSP = chiTietSanPham.MaSP;
        return View(chiTietSanPham);
    }

    // GET: Sửa size/tồn kho (Sử dụng khóa kép: MaSP và Size)
    public async Task<IActionResult> EditProductDetail(string maSP, string size)
    {
        if (!IsAdmin()) return RedirectToAction("Login", "Account");

        var chiTiet = await _context.ChiTietSanPhams
            .FirstOrDefaultAsync(ct => ct.MaSP == maSP && ct.Size == size);

        if (chiTiet == null) return NotFound();

        return View(chiTiet);
    }

    // POST: Sửa size/tồn kho (chỉ cho phép sửa Số lượng) hoặc Xóa
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditProductDetail(string maSP, string size, ChiTietSanPham chiTietSanPham, string action)
    {
        if (!IsAdmin()) return RedirectToAction("Login", "Account");

        var existingDetail = await _context.ChiTietSanPhams
            .FirstOrDefaultAsync(c => c.MaSP == maSP && c.Size == size);

        if (existingDetail == null) return NotFound();

        // Nếu người dùng chọn XÓA
        if (action == "Delete")
        {
            _context.ChiTietSanPhams.Remove(existingDetail);
            await _context.SaveChangesAsync();
            TempData["Success"] = $"Xóa Size {existingDetail.Size} thành công.";
            return RedirectToAction(nameof(Details), new { id = maSP });
        }

        // Nếu người dùng chọn SỬA (chỉ sửa số lượng)
        ModelState.Remove("SanPham");
        ModelState.Remove("Size");
        ModelState.Remove("MaSP");

        if (ModelState.IsValid)
        {
            try
            {
                existingDetail.SoLuong = chiTietSanPham.SoLuong;
                _context.ChiTietSanPhams.Update(existingDetail);
                await _context.SaveChangesAsync();

                TempData["Success"] = $"Cập nhật Số lượng Size {existingDetail.Size} thành công.";
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!_context.ChiTietSanPhams.Any(e => e.MaSP == maSP && e.Size == size)) return NotFound();
                else throw;
            }
            return RedirectToAction(nameof(Details), new { id = maSP });
        }

        TempData["Error"] = "Lỗi khi cập nhật Số lượng. Vui lòng kiểm tra dữ liệu.";
        chiTietSanPham.MaSP = maSP;
        chiTietSanPham.Size = size;
        return View(chiTietSanPham);
    }
}