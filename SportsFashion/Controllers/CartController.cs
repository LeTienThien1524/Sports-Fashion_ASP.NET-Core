using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SportsFashion.Data;
using SportsFashion.Models;
using System.Text.Json;

namespace SportsFashion.Controllers
{
    public class CartController : Controller
    {
        private readonly SportsFashionContext _context;

        public CartController(SportsFashionContext context)
        {
            _context = context;
        }

        #region Tầng Hàm Bổ Trợ (Helpers)

        private int? CurrentUserId => HttpContext.Session.GetInt32("MaND");

        private List<CartItem> GetSessionCart()
        {
            var json = HttpContext.Session.GetString("GioHang");
            if (string.IsNullOrEmpty(json))
            {
                return new List<CartItem>();
            }
            return JsonSerializer.Deserialize<List<CartItem>>(json) ?? new List<CartItem>();
        }

        private void SaveSessionCart(List<CartItem> cart)
        {
            HttpContext.Session.SetString("GioHang", JsonSerializer.Serialize(cart));

            // ĐÃ CHỈNH SỬA: Đếm số lượng sản phẩm khác nhau (Số dòng sản phẩm) thay vì cộng dồn số lượng
            HttpContext.Session.SetInt32("CartCount", cart.Count);
        }

        private async Task<List<CartItem>> GetDatabaseCart(int maND)
        {
            var gioHang = await _context.GioHangs
                .Include(x => x.ChiTietGioHangs)
                .ThenInclude(x => x.SanPham)
                .FirstOrDefaultAsync(x => x.MaND == maND && x.TrangThai == "Chưa đặt hàng");

            if (gioHang == null)
            {
                return new List<CartItem>();
            }

            return gioHang.ChiTietGioHangs
                .Select(x => new CartItem
                {
                    MaSP = x.MaSP,
                    TenSP = x.SanPham.TenSP,
                    HinhAnh = x.SanPham.HinhAnh,
                    Gia = x.SanPham.Gia,
                    Size = x.Size,
                    SoLuong = x.SoLuong
                }).ToList();
        }

        private async Task SaveDatabaseCart(int maND, List<CartItem> cart)
        {
            var gioHang = await _context.GioHangs
                .Include(x => x.ChiTietGioHangs)
                .FirstOrDefaultAsync(x => x.MaND == maND && x.TrangThai == "Chưa đặt hàng");

            if (gioHang == null)
            {
                gioHang = new GioHang
                {
                    MaGH = $"GH{DateTime.Now.Ticks}",
                    MaND = maND,
                    TrangThai = "Chưa đặt hàng",
                    NgayTao = DateTime.Now
                };
                _context.GioHangs.Add(gioHang);
                await _context.SaveChangesAsync();
            }

            var oldItems = await _context.ChiTietGioHangs
                .Where(x => x.MaGH == gioHang.MaGH)
                .ToListAsync();

            _context.ChiTietGioHangs.RemoveRange(oldItems);
            await _context.SaveChangesAsync();

            var newItems = cart.Select(x => new ChiTietGioHang
            {
                MaGH = gioHang.MaGH,
                MaSP = x.MaSP,
                Size = x.Size,
                SoLuong = x.SoLuong
            });

            await _context.ChiTietGioHangs.AddRangeAsync(newItems);
            await _context.SaveChangesAsync();

            // ĐÃ CHỈNH SỬA: Đếm số lượng sản phẩm khác nhau (Số dòng sản phẩm) thay vì cộng dồn số lượng
            HttpContext.Session.SetInt32("CartCount", cart.Count);
        }

        private async Task<List<CartItem>> GetCart()
        {
            if (CurrentUserId.HasValue)
            {
                return await GetDatabaseCart(CurrentUserId.Value);
            }
            return GetSessionCart();
        }

        private async Task SaveCart(List<CartItem> cart)
        {
            if (CurrentUserId.HasValue)
            {
                await SaveDatabaseCart(CurrentUserId.Value, cart);
            }
            else
            {
                SaveSessionCart(cart);
            }
        }

        #endregion

        #region Các Action Nghiệp Vụ Giỏ Hàng

        public async Task<IActionResult> Index()
        {
            var cart = await GetCart();
            return View(cart);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddToCart(string maSP, string size, int soLuong = 1)
        {
            var product = await _context.SanPhams.FirstOrDefaultAsync(x => x.MaSP == maSP);
            if (product == null)
            {
                TempData["Error"] = "Sản phẩm không tồn tại trên hệ thống.";
                return RedirectToAction("Index", "Home");
            }

            var stock = await _context.ChiTietSanPhams
                .FirstOrDefaultAsync(x => x.MaSP == maSP && x.Size == size);

            if (stock == null)
            {
                TempData["Error"] = "Kích cỡ sản phẩm hiện tại không còn tồn tại.";
                return RedirectToAction("Details", "Home", new { id = maSP });
            }

            var cart = await GetCart();
            var item = cart.FirstOrDefault(x => x.MaSP == maSP && x.Size == size);

            if (item == null)
            {
                if (soLuong > stock.SoLuong)
                {
                    TempData["Error"] = $"Số lượng yêu cầu vượt quá tồn kho. Chỉ còn {stock.SoLuong} sản phẩm.";
                    return RedirectToAction("Details", "Home", new { id = maSP });
                }

                cart.Add(new CartItem
                {
                    MaSP = product.MaSP,
                    TenSP = product.TenSP,
                    Gia = product.Gia,
                    HinhAnh = product.HinhAnh,
                    Size = size,
                    SoLuong = soLuong
                });
            }
            else
            {
                if (item.SoLuong + soLuong > stock.SoLuong)
                {
                    TempData["Error"] = $"Số lượng sản phẩm trong giỏ kết hợp vượt quá kho hàng (Tối đa: {stock.SoLuong}).";
                    return RedirectToAction(nameof(Index));
                }
                item.SoLuong += soLuong;
            }

            await SaveCart(cart);
            TempData["Success"] = "Đã thêm sản phẩm vào giỏ hàng thành công.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> UpdateQuantity(string maSP, string size, int soLuong)
        {
            try
            {
                var cart = await GetCart();
                var item = cart.FirstOrDefault(x => x.MaSP == maSP && x.Size == size);

                if (item == null)
                {
                    return Json(new { success = false, message = "Không tìm thấy mặt hàng trong giỏ hàng." });
                }

                var stock = await _context.ChiTietSanPhams
                    .FirstOrDefaultAsync(x => x.MaSP == maSP && x.Size == size);

                if (stock == null)
                {
                    return Json(new { success = false, message = "Dữ liệu phân loại kích cỡ không hợp lệ." });
                }

                if (soLuong <= 0)
                {
                    cart.Remove(item);
                }
                else
                {
                    if (soLuong > stock.SoLuong)
                    {
                        return Json(new { success = false, message = $"Kho hàng chỉ còn tối đa {stock.SoLuong} sản phẩm kích cỡ này." });
                    }
                    item.SoLuong = soLuong;
                }

                await SaveCart(cart);

                return Json(new
                {
                    success = true,
                    total = item != null ? item.ThanhTien : 0,
                    cartTotal = cart.Sum(x => x.ThanhTien)
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        public async Task<IActionResult> Remove(string maSP, string size)
        {
            var cart = await GetCart();
            var item = cart.FirstOrDefault(x => x.MaSP == maSP && x.Size == size);

            if (item != null)
            {
                cart.Remove(item);
                await SaveCart(cart);
                TempData["Success"] = "Đã loại bỏ mặt hàng khỏi giỏ thành công.";
            }

            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Clear()
        {
            await SaveCart(new List<CartItem>());
            TempData["Success"] = "Đã xóa sạch toàn bộ giỏ hàng hiện hành.";
            return RedirectToAction(nameof(Index));
        }

        #endregion

        #region Quy Trình Checkout Mua Hàng Kiểu Shopee

        [HttpGet]
        public async Task<IActionResult> Checkout(List<string> selectedItems)
        {
            if (!CurrentUserId.HasValue)
            {
                TempData["Error"] = "Vui lòng đăng nhập hệ thống để thực hiện mua hàng.";
                return RedirectToAction("Login", "Account");
            }

            if (selectedItems == null || !selectedItems.Any())
            {
                TempData["Error"] = "Vui lòng tích chọn ít nhất một sản phẩm để tiến hành đặt hàng.";
                return RedirectToAction(nameof(Index));
            }

            var allCart = await GetCart();

            var checkoutItems = allCart.Where(item =>
                selectedItems.Contains($"{item.MaSP}|{item.Size}")).ToList();

            if (!checkoutItems.Any())
            {
                TempData["Error"] = "Danh sách sản phẩm bạn chọn mua không khả dụng.";
                return RedirectToAction(nameof(Index));
            }

            var user = await _context.NguoiDungs.FindAsync(CurrentUserId.Value);
            ViewBag.UserTenND = user?.TenND;
            ViewBag.UserSdt = user?.SoDienThoai;
            ViewBag.UserDiaChi = user?.DiaChi;

            ViewBag.Total = checkoutItems.Sum(x => x.ThanhTien);
            ViewBag.SelectedItems = selectedItems;

            return View(checkoutItems);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Checkout(string nguoiNhan, string sdt, string diaChi, string phuongThucTT, List<string> selectedItems)
        {
            if (!CurrentUserId.HasValue)
                return RedirectToAction("Login", "Account");

            if (selectedItems == null || !selectedItems.Any())
            {
                TempData["Error"] = "Dữ liệu đơn hàng chốt mua không hợp lệ.";
                return RedirectToAction(nameof(Index));
            }

            var allCart = await GetCart();

            var checkoutItems = allCart.Where(item => selectedItems.Contains($"{item.MaSP}|{item.Size}")).ToList();
            var remainingItems = allCart.Where(item => !selectedItems.Contains($"{item.MaSP}|{item.Size}")).ToList();

            if (!checkoutItems.Any())
            {
                TempData["Error"] = "Vui lòng tích chọn mặt hàng muốn thanh toán.";
                return RedirectToAction(nameof(Index));
            }

            foreach (var item in checkoutItems)
            {
                var stock = await _context.ChiTietSanPhams
                    .FirstOrDefaultAsync(x => x.MaSP == item.MaSP && x.Size == item.Size);

                if (stock == null || stock.SoLuong < item.SoLuong)
                {
                    TempData["ErrorMessage"] = $"Sản phẩm <strong>{item.TenSP} (Size {item.Size})</strong> hiện tại đã hết hoặc không đủ cung ứng.";
                    return RedirectToAction(nameof(Checkout), new { selectedItems = selectedItems });
                }
                stock.SoLuong -= item.SoLuong;
            }

            var donHang = new DonHang
            {
                MaDH = $"DH{DateTime.Now.Ticks}",
                MaND = CurrentUserId.Value,
                NgayDat = DateTime.Now,
                TenNguoiNhan = nguoiNhan,
                SoDienThoai = sdt,
                DiaChiGiaoHang = diaChi,
                PhuongThucTT = phuongThucTT,
                TrangThai = phuongThucTT == "VNPay" ? "Chờ thanh toán" : "Chờ xử lý",
                TongTien = checkoutItems.Sum(x => x.ThanhTien)
            };

            _context.DonHangs.Add(donHang);

            foreach (var item in checkoutItems)
            {
                _context.ChiTietDonHangs.Add(new ChiTietDonHang
                {
                    MaDH = donHang.MaDH,
                    MaSP = item.MaSP,
                    Size = item.Size,
                    SoLuong = item.SoLuong,
                    GiaBan = item.Gia
                });
            }

            await _context.SaveChangesAsync();

            await SaveCart(remainingItems);

            if (phuongThucTT == "VNPay")
            {
                return RedirectToAction("CreatePaymentUrl", "Payment", new
                {
                    amount = donHang.TongTien,
                    orderId = donHang.MaDH
                });
            }

            return RedirectToAction(nameof(Success));
        }

        public IActionResult Success()
        {
            return View();
        }

        #endregion
    }
}