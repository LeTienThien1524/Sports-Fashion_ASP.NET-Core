using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SportsFashion.Data;

namespace SportsFashion.Controllers
{
    public class HomeController : Controller
    {
        private readonly SportsFashionContext _context;

        public HomeController(SportsFashionContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index(
            string? searchString,
            string? categoryId,
            decimal? minPrice,
            decimal? maxPrice,
            string? sortOrder,
            int page = 1)
        {
            const int pageSize = 8;

            var query = _context.SanPhams
                .Include(x => x.DanhMuc)
                .Include(x => x.ChiTietSanPhams)
                .AsQueryable();

            // 1. Bộ lọc tìm kiếm theo Tên hoặc Mã chuỗi
            if (!string.IsNullOrWhiteSpace(searchString))
            {
                query = query.Where(x =>
                    x.TenSP.Contains(searchString) ||
                    x.MaSP.Contains(searchString));
            }

            // 2. Bộ lọc theo danh mục sản phẩm
            if (!string.IsNullOrWhiteSpace(categoryId))
            {
                query = query.Where(x => x.MaDM == categoryId);
            }

            // 3. Bộ lọc giá tối thiểu
            if (minPrice.HasValue)
            {
                query = query.Where(x => x.Gia >= minPrice.Value);
            }

            // 4. Bộ lọc giá tối đa
            if (maxPrice.HasValue)
            {
                query = query.Where(x => x.Gia <= maxPrice.Value);
            }

            // 5. Xử lý sắp xếp linh hoạt
            query = sortOrder switch
            {
                "price_asc" => query.OrderBy(x => x.Gia),
                "price_desc" => query.OrderByDescending(x => x.Gia),
                "name_asc" => query.OrderBy(x => x.TenSP),
                "name_desc" => query.OrderByDescending(x => x.TenSP),
                _ => query.OrderByDescending(x => x.MaSP) // Mặc định hiển thị sản phẩm mới nhất
            };

            var totalItems = await query.CountAsync();
            var totalPages = (int)Math.Ceiling(totalItems / (double)pageSize);

            if (page < 1) page = 1;
            if (page > totalPages && totalPages > 0) page = totalPages;

            var products = await query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            // Gửi dữ liệu đồng bộ ra View
            ViewBag.DanhMucs = await _context.DanhMucs.OrderBy(x => x.TenDM).ToListAsync();
            ViewBag.CurrentSearch = searchString;
            ViewBag.CurrentCategory = categoryId;
            ViewBag.CurrentMinPrice = minPrice;
            ViewBag.CurrentMaxPrice = maxPrice;
            ViewBag.CurrentSort = sortOrder;
            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = totalPages;
            ViewBag.TotalItems = totalItems;

            return View(products);
        }

        public async Task<IActionResult> Details(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                return NotFound();
            }

            var product = await _context.SanPhams
                .Include(x => x.DanhMuc)
                .Include(x => x.ChiTietSanPhams)
                .FirstOrDefaultAsync(x => x.MaSP == id);

            if (product == null)
            {
                return NotFound();
            }

            // Lấy danh sách sản phẩm liên quan thuộc cùng danh mục (Loại trừ sản phẩm hiện tại)
            var relatedProducts = await _context.SanPhams
                .Include(x => x.DanhMuc)
                .Where(x => x.MaDM == product.MaDM && x.MaSP != product.MaSP)
                .Take(4)
                .ToListAsync();

            ViewBag.RelatedProducts = relatedProducts;

            return View(product);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View();
        }
    }
}