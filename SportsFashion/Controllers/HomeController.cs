using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SportsFashion.Data;
using Microsoft.AspNetCore.Http;

public class HomeController : Controller
{
    private readonly SportsFashionContext _context;
    // Inject IHttpContextAccessor
    private readonly IHttpContextAccessor _httpContextAccessor;

    // CONSTRUCTOR: Nhận thêm IHttpContextAccessor
    public HomeController(SportsFashionContext context, IHttpContextAccessor httpContextAccessor)
    {
        _context = context;
        _httpContextAccessor = httpContextAccessor;
    }

    // string minPrice, string maxPrice vào tham số
    public async Task<IActionResult> Index(string searchString, string categoryId, string minPrice, string maxPrice, int page = 1)
    {
        var cartController = new CartController(_context);

        // Gán Context hiện tại cho CartController để nó có thể truy cập Session
        cartController.ControllerContext = new ControllerContext { HttpContext = _httpContextAccessor.HttpContext };

        int pageSize = 8; // Số sản phẩm trên mỗi trang

        // 1. Query cơ bản
        var productsQuery = _context.SanPhams.Include(p => p.DanhMuc).AsQueryable();

        // 2. Lọc (Tìm kiếm & Danh mục)
        if (!string.IsNullOrEmpty(searchString))
        {
            productsQuery = productsQuery.Where(p => p.TenSP.Contains(searchString));
        }
        if (!string.IsNullOrEmpty(categoryId))
        {
            productsQuery = productsQuery.Where(p => p.MaDM == categoryId);
        }

        decimal? min = null;
        decimal? max = null;

        // Chuyển đổi minPrice từ string sang decimal an toàn
        if (decimal.TryParse(minPrice, out decimal resultMin))
        {
            min = resultMin;
            // Truyền giá trị string về View để giữ lại trên ô input
            ViewData["minPrice"] = minPrice;
        }

        // Chuyển đổi maxPrice từ string sang decimal an toàn
        if (decimal.TryParse(maxPrice, out decimal resultMax))
        {
            max = resultMax;
            ViewData["maxPrice"] = maxPrice;
        }

        // Áp dụng điều kiện lọc: Giá >= MinPrice
        if (min.HasValue)
        {
            productsQuery = productsQuery.Where(p => p.Gia >= min.Value);
        }

        // Áp dụng điều kiện lọc: Giá <= MaxPrice
        if (max.HasValue)
        {
            productsQuery = productsQuery.Where(p => p.Gia <= max.Value);
        }

        // 4. Phân trang
        // Tổng số sản phẩm thỏa mãn điều kiện
        int totalItems = await productsQuery.CountAsync();

        // Tính tổng số trang
        int totalPages = (int)Math.Ceiling(totalItems / (double)pageSize);

        // Lấy dữ liệu trang hiện tại
        var products = await productsQuery
                            .Skip((page - 1) * pageSize)
                            .Take(pageSize)
                            .ToListAsync();

        // 5. Truyền dữ liệu bổ sung ra View
        ViewBag.DanhMucs = await _context.DanhMucs.ToListAsync();
        ViewBag.CurrentFilter = searchString;
        ViewBag.CurrentCategory = categoryId;

        // Dữ liệu phân trang
        ViewBag.CurrentPage = page;
        ViewBag.TotalPages = totalPages;
        ViewBag.TotalItems = totalItems;

        return View(products);
    }

    public async Task<IActionResult> Details(string id)
    {
        if (id == null) return NotFound();

        var product = await _context.SanPhams
            .Include(p => p.ChiTietSanPhams)
            .FirstOrDefaultAsync(m => m.MaSP == id);

        if (product == null) return NotFound();

        return View(product);
    }

    public IActionResult Privacy()
    {
        return View();
    }
}