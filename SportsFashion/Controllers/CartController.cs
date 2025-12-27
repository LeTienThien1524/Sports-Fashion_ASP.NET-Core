using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SportsFashion.Data;
using SportsFashion.Models;
using System.Text.Json;

public class CartController : Controller
{
    private readonly SportsFashionContext _context;

    public CartController(SportsFashionContext context)
    {
        _context = context;
    }

    private List<CartItem> GetCart()
    {
        int? maND = HttpContext.Session.GetInt32("MaND");
        List<CartItem> sessionCart = new List<CartItem>();

        var session = HttpContext.Session.GetString("GioHang");
        if (session != null)
            sessionCart = JsonSerializer.Deserialize<List<CartItem>>(session) ?? new List<CartItem>();

        if (maND.HasValue)
        {
            var ghDB = _context.GioHangs
                .Include(g => g.ChiTietGioHangs)
                .ThenInclude(ct => ct.SanPham)
                .FirstOrDefault(g => g.MaND == maND.Value && g.TrangThai == "Chờ xử lý");

            if (sessionCart.Count > 0)
            {
                if (ghDB == null)
                {
                    ghDB = new GioHang
                    {
                        MaGH = "GH" + DateTime.Now.Ticks,
                        MaND = maND.Value,
                        TrangThai = "Chờ xử lý",
                        ChiTietGioHangs = new List<ChiTietGioHang>()
                    };
                    _context.GioHangs.Add(ghDB);
                }

                foreach (var item in sessionCart)
                {
                    var existingItem = ghDB.ChiTietGioHangs
                        .FirstOrDefault(ct => ct.MaSP == item.MaSP && ct.Size == item.Size);

                    if (existingItem != null)
                    {
                        existingItem.SoLuong += item.SoLuong;
                    }
                    else
                    {
                        ghDB.ChiTietGioHangs.Add(new ChiTietGioHang
                        {
                            MaGH = ghDB.MaGH,
                            MaSP = item.MaSP,
                            Size = item.Size,
                            SoLuong = item.SoLuong
                        });
                    }
                }

                _context.SaveChanges();
                HttpContext.Session.Remove("GioHang");
            }

            if (ghDB != null)
            {
                ghDB = _context.GioHangs
                    .Include(g => g.ChiTietGioHangs)
                    .ThenInclude(ct => ct.SanPham)
                    .FirstOrDefault(g => g.MaGH == ghDB.MaGH);

                if (ghDB != null)
                {
                    sessionCart = ghDB.ChiTietGioHangs.Select(ct => new CartItem
                    {
                        MaSP = ct.MaSP,
                        TenSP = ct.SanPham?.TenSP ?? "Sản phẩm đã bị xóa",
                        HinhAnh = ct.SanPham?.HinhAnh ?? "no-image.jpg",
                        Gia = ct.SanPham?.Gia ?? 0,
                        Size = ct.Size,
                        SoLuong = ct.SoLuong
                    }).ToList();
                }
            }
        }

        int uniqueProductCount = sessionCart.Count;
        HttpContext.Session.SetInt32("CartCount", uniqueProductCount);

        return sessionCart;
    }

    private void SaveCart(List<CartItem> cart)
    {
        int? maND = HttpContext.Session.GetInt32("MaND");

        if (maND.HasValue)
        {
            var gh = _context.GioHangs
                .Include(g => g.ChiTietGioHangs)
                .FirstOrDefault(g => g.MaND == maND.Value && g.TrangThai == "Chờ xử lý");

            if (gh == null)
            {
                gh = new GioHang
                {
                    MaGH = "GH" + DateTime.Now.Ticks,
                    MaND = maND.Value,
                    TrangThai = "Chờ xử lý"
                };
                _context.GioHangs.Add(gh);
            }

            if (gh.ChiTietGioHangs != null)
                _context.ChiTietGioHangs.RemoveRange(gh.ChiTietGioHangs);

            if (cart.Count > 0)
            {
                gh.ChiTietGioHangs = cart.Select(c => new ChiTietGioHang
                {
                    MaGH = gh.MaGH,
                    MaSP = c.MaSP,
                    Size = c.Size,
                    SoLuong = c.SoLuong
                }).ToList();
            }
            else
            {
                gh.ChiTietGioHangs = new List<ChiTietGioHang>();
            }

            _context.SaveChanges();
            HttpContext.Session.Remove("GioHang");
        }
        else
        {
            HttpContext.Session.SetString("GioHang", JsonSerializer.Serialize(cart));
        }

        int uniqueProductCount = cart.Count;
        HttpContext.Session.SetInt32("CartCount", uniqueProductCount);
    }

    public IActionResult Index()
    {
        return View(GetCart());
    }

    [HttpPost]
    public IActionResult AddToCart(string maSP, string size, int soLuong, string returnUrl)
    {
        var cart = GetCart();
        var item = cart.FirstOrDefault(p => p.MaSP == maSP && p.Size == size);

        string tenSP = "";
        string message = null;

        if (item != null)
        {
            item.SoLuong += soLuong;
            tenSP = item.TenSP;

            if (item.SoLuong <= 0)
            {
                cart.Remove(item);
            }
            else
            {
                message = $"Đã cập nhật số lượng sản phẩm **{tenSP} ({size})** lên **{item.SoLuong}** thành công! ✨";
            }
        }
        else if (soLuong > 0)
        {
            var product = _context.SanPhams.Find(maSP);
            if (product != null)
            {
                tenSP = product.TenSP;
                cart.Add(new CartItem
                {
                    MaSP = product.MaSP,
                    TenSP = product.TenSP,
                    Gia = product.Gia,
                    HinhAnh = product.HinhAnh,
                    Size = size,
                    SoLuong = soLuong
                });
                message = $"Đã thêm sản phẩm **{tenSP} ({size})** vào giỏ hàng thành công!";
            }
        }

        SaveCart(cart);

        if (!string.IsNullOrEmpty(message))
        {
            TempData["SuccessMessage"] = message;
        }

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return Redirect(returnUrl);
        }
        return RedirectToAction("Index", "Home");
    }

    public IActionResult Remove(string maSP, string size)
    {
        var cart = GetCart();
        var item = cart.FirstOrDefault(p => p.MaSP == maSP && p.Size == size);
        string tenSP = item?.TenSP;

        if (item != null)
        {
            cart.Remove(item);
            SaveCart(cart);
            TempData["SuccessMessage"] = $"Đã xóa sản phẩm {tenSP} khỏi giỏ hàng.";
        }

        return RedirectToAction("Index");
    }

    [HttpGet]
    public IActionResult Checkout()
    {
        if (HttpContext.Session.GetInt32("MaND") == null)
            return RedirectToAction("Login", "Account");

        var cart = GetCart();
        decimal total = cart.Sum(c => c.Gia > 0 ? c.ThanhTien : 0);

        if (cart.Count == 0 || total <= 0)
        {
            TempData["ErrorMessage"] = "Giỏ hàng của bạn đang trống hoặc tổng tiền không hợp lệ để tiến hành thanh toán.";
            return RedirectToAction("Index");
        }

        ViewBag.Total = total;
        return View();
    }

    [HttpPost]
    public IActionResult Checkout(string diaChi, string sdt, string nguoiNhan, string phuongThucTT)
    {
        var cart = GetCart();
        decimal total = cart.Sum(c => c.Gia > 0 ? c.ThanhTien : 0);

        if (HttpContext.Session.GetInt32("MaND") == null || cart.Count == 0 || total <= 0)
        {
            TempData["ErrorMessage"] = "Giỏ hàng không hợp lệ để tiến hành thanh toán.";
            return RedirectToAction("Index");
        }

        int maND = HttpContext.Session.GetInt32("MaND").Value;

        var order = new DonHang
        {
            MaDH = "DH" + DateTime.Now.Ticks,
            MaND = maND,
            NgayDat = DateTime.Now,
            TrangThai = "Chờ xử lý",
            TongTien = total,
            TenNguoiNhan = nguoiNhan,
            SoDienThoai = sdt,
            DiaChiGiaoHang = diaChi,
            PhuongThucTT = phuongThucTT ?? "COD"
        };
        _context.DonHangs.Add(order);

        foreach (var c in cart)
        {
            if (c.Gia <= 0 || string.IsNullOrEmpty(c.MaSP) || string.IsNullOrEmpty(c.Size)) continue;

            _context.ChiTietDonHangs.Add(new ChiTietDonHang
            {
                MaDH = order.MaDH,
                MaSP = c.MaSP,
                Size = c.Size,
                SoLuong = c.SoLuong,
                GiaBan = c.Gia
            });

            var productDetail = _context.ChiTietSanPhams
                                        .FirstOrDefault(pd => pd.MaSP == c.MaSP && pd.Size == c.Size);
            if (productDetail != null)
            {
                productDetail.SoLuong -= c.SoLuong;
                if (productDetail.SoLuong < 0) productDetail.SoLuong = 0;
            }
        }

        var gh = _context.GioHangs
            .Include(g => g.ChiTietGioHangs)
            .FirstOrDefault(g => g.MaND == maND && g.TrangThai == "Chờ xử lý");

        if (gh != null)
        {
            _context.ChiTietGioHangs.RemoveRange(gh.ChiTietGioHangs);
            _context.GioHangs.Remove(gh);
        }

        try
        {
            _context.SaveChanges();

            HttpContext.Session.Remove("GioHang");
            HttpContext.Session.Remove("CartCount");

            TempData["SuccessMessage"] = "Bạn đã đặt hàng thành công! Đơn hàng đang được xử lý.";
            TempData["Total"] = total.ToString("N0") + " đ";
            TempData["NguoiNhan"] = nguoiNhan;
            TempData["DiaChi"] = diaChi;

            return RedirectToAction("Success", "Cart");
        }
        catch (Microsoft.EntityFrameworkCore.DbUpdateException ex)
        {
            string innerError = ex.InnerException?.Message ?? ex.Message;

            foreach (var entry in _context.ChangeTracker.Entries())
            {
                entry.State = EntityState.Detached;
            }

            TempData["ErrorMessage"] = $"Lỗi: Đặt hàng thất bại. Chi tiết lỗi: {innerError}";
            return RedirectToAction("Index", "Cart");
        }
    }

    public IActionResult Success()
    {
        return View();
    }
}