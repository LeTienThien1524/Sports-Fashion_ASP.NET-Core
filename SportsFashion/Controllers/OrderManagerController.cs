using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SportsFashion.Data;
using SportsFashion.Models;

public class OrderManagerController : Controller
{
    private readonly SportsFashionContext _context;

    public OrderManagerController(SportsFashionContext context)
    {
        _context = context;
    }

    // Kiểm tra quyền Admin
    private bool IsAdmin()
    {
        return HttpContext.Session.GetString("Quyen") == "Admin";
    }

    // Danh sách trạng thái hợp lệ theo yêu cầu của bạn
    private static readonly List<string> ValidStatuses = new List<string>
    {
        "Chờ xử lý",
        "Đang giao",
        "Đã giao",
        "Đã hủy"
    };

    // Xem danh sách đơn hàng
    public async Task<IActionResult> Index()
    {
        if (!IsAdmin()) return RedirectToAction("Login", "Account");

        var orders = await _context.DonHangs
                                   .Include(d => d.NguoiDung)
                                   .OrderByDescending(d => d.NgayDat)
                                   .ToListAsync();
        return View(orders);
    }

    // Xem chi tiết đơn hàng
    public async Task<IActionResult> Details(string id)
    {
        if (!IsAdmin()) return RedirectToAction("Login", "Account");

        var order = await _context.DonHangs
            .Include(d => d.NguoiDung)
            .Include(d => d.ChiTietDonHangs)
                .ThenInclude(ct => ct.SanPham)
            .FirstOrDefaultAsync(m => m.MaDH == id);

        if (order == null) return NotFound();

        ViewBag.ValidStatuses = ValidStatuses; // Truyền danh sách trạng thái ra View

        return View(order);
    }

    // Cập nhật trạng thái đơn hàng và tồn kho
    [HttpPost]
    public async Task<IActionResult> UpdateStatus(string id, string trangThai)
    {
        if (!IsAdmin())
        {
            TempData["Error"] = "Bạn không có quyền thực hiện chức năng này.";
            return RedirectToAction("Login", "Account");
        }

        // Cần tải cả chi tiết đơn hàng để có thông tin sản phẩm và size
        var order = await _context.DonHangs
            .Include(d => d.ChiTietDonHangs)
            .FirstOrDefaultAsync(d => d.MaDH == id);

        if (order == null)
        {
            TempData["Error"] = $"Không tìm thấy đơn hàng {id} cần cập nhật.";
            return RedirectToAction(nameof(Index));
        }

        string oldStatus = order.TrangThai;
        string newStatus = trangThai;

        // 1. Kiểm tra trạng thái đầu vào có hợp lệ không
        if (!ValidStatuses.Contains(newStatus))
        {
            TempData["Error"] = $"Trạng thái '{newStatus}' không hợp lệ. Vui lòng chọn trong danh sách cho phép.";
            return RedirectToAction(nameof(Details), new { id = id });
        }

        // 2. Ngăn không cho thay đổi trạng thái nếu đơn hàng đã là trạng thái cuối
        if (oldStatus == "Đã hủy" || oldStatus == "Đã giao")
        {
            if (oldStatus != newStatus)
            {
                TempData["Error"] = $"Không thể thay đổi trạng thái đơn hàng {id} vì nó đã ở trạng thái cuối cùng là '{oldStatus}'.";
                return RedirectToAction(nameof(Details), new { id = id });
            }
            // Nếu trạng thái mới trùng với trạng thái cũ, bỏ qua nhưng hiện Success
            TempData["Success"] = $"Trạng thái đơn hàng {id} vẫn là '{oldStatus}'.";
            return RedirectToAction(nameof(Details), new { id = id });
        }

        // --- 3. LOGIC CẬP NHẬT TỒN KHO DỰA TRÊN SỰ CHUYỂN ĐỔI ---

        // TRỪ TỒN KHO: Khi đơn hàng được chuyển sang trạng thái "Đang giao" (hoặc "Đã giao") lần đầu
        // Ta sử dụng "Chờ xử lý" -> "Đang giao" làm trigger chính cho việc trừ tồn kho
        if (newStatus == "Đang giao" && oldStatus == "Chờ xử lý")
        {
            await UpdateStock(order.MaDH, true); // true = TRỪ tồn kho
            TempData["Success"] = $"Xác nhận đơn hàng {id} thành công và ĐÃ TRỪ TỒN KHO.";
        }
        // CỘNG LẠI TỒN KHO: Khi đơn hàng bị "Đã hủy"
        else if (newStatus == "Đã hủy" && oldStatus != "Đã hủy")
        {
            // Chỉ cộng lại nếu tồn kho đã bị trừ (tức là trạng thái cũ không phải là "Chờ xử lý")
            if (oldStatus != "Chờ xử lý")
            {
                await UpdateStock(order.MaDH, false); // false = CỘNG tồn kho
                TempData["Success"] = $"Hủy đơn hàng {id} thành công và ĐÃ CỘNG LẠI TỒN KHO.";
            }
            else
            {
                TempData["Success"] = $"Hủy đơn hàng {id} thành công. (Chưa trừ tồn kho trước đó)";
            }
        }
        else
        {
            TempData["Success"] = $"Cập nhật trạng thái đơn hàng {id} thành '{newStatus}' thành công!";
        }

        // 4. Cập nhật trạng thái cuối cùng
        order.TrangThai = newStatus;
        await _context.SaveChangesAsync();

        return RedirectToAction(nameof(Details), new { id = order.MaDH });
    }

    // Phương thức hỗ trợ cập nhật tồn kho
    private async Task UpdateStock(string orderId, bool isDeduction)
    {
        // Lấy tất cả chi tiết đơn hàng cho orderId này
        var orderDetails = await _context.ChiTietDonHangs
            .Where(ct => ct.MaDH == orderId)
            .ToListAsync();

        foreach (var detail in orderDetails)
        {
            // 1. Tải ChiTietSanPham (tồn kho cho từng size/sản phẩm)
            var productDetail = await _context.ChiTietSanPhams
                .FirstOrDefaultAsync(cts => cts.MaSP == detail.MaSP && cts.Size == detail.Size);

            if (productDetail != null)
            {
                if (isDeduction)
                {
                    // TRỪ tồn kho khi xác nhận
                    productDetail.SoLuong -= detail.SoLuong;
                    if (productDetail.SoLuong < 0) productDetail.SoLuong = 0; // Đảm bảo số lượng không âm
                }
                else
                {
                    // CỘNG lại tồn kho khi hủy/hoàn trả
                    productDetail.SoLuong += detail.SoLuong;
                }

                _context.Update(productDetail); // Đánh dấu entity để cập nhật
            }
        }
        // 2. Lưu tất cả thay đổi tồn kho cùng lúc
        await _context.SaveChangesAsync();
    }
}