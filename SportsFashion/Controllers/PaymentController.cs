using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SportsFashion.Data;

namespace SportsFashion.Controllers
{
    public class PaymentController : Controller
    {
        private readonly SportsFashionContext _context;
        private readonly IConfiguration _configuration;

        public PaymentController(
            SportsFashionContext context,
            IConfiguration configuration)
        {
            _context = context;
            _configuration = configuration;
        }

        [HttpGet]
        public IActionResult CreatePaymentUrl(
            decimal amount,
            string orderId)
        {
            /*
             * Cấu hình trong appsettings.json:
             *
             * "VNPay": {
             *   "TmnCode": "YOUR_TMN_CODE",
             *   "HashSecret": "YOUR_HASH_SECRET",
             *   "BaseUrl": "https://sandbox.vnpayment.vn/paymentv2/vpcpay.html",
             *   "ReturnUrl": "https://localhost:7185/Payment/PaymentCallback"
             * }
             */

            string tmnCode =
                _configuration["VNPay:TmnCode"];

            string hashSecret =
                _configuration["VNPay:HashSecret"];

            string baseUrl =
                _configuration["VNPay:BaseUrl"];

            string returnUrl =
                _configuration["VNPay:ReturnUrl"];

            string createDate =
                DateTime.Now.ToString("yyyyMMddHHmmss");

            string txnRef =
                orderId;

            var vnpParams =
                new SortedDictionary<string, string>
                {
                    { "vnp_Version", "2.1.0" },
                    { "vnp_Command", "pay" },
                    { "vnp_TmnCode", tmnCode },
                    { "vnp_Amount", ((long)(amount * 100)).ToString() },
                    { "vnp_CreateDate", createDate },
                    { "vnp_CurrCode", "VND" },
                    { "vnp_IpAddr", HttpContext.Connection.RemoteIpAddress?.ToString() ?? "127.0.0.1" },
                    { "vnp_Locale", "vn" },
                    { "vnp_OrderInfo", $"Thanh toan don hang {orderId}" },
                    { "vnp_OrderType", "other" },
                    { "vnp_ReturnUrl", returnUrl },
                    { "vnp_TxnRef", txnRef }
                };

            string queryString =
                string.Join("&",
                    vnpParams.Select(x =>
                        $"{x.Key}={Uri.EscapeDataString(x.Value)}"));

            using var hmac =
                new System.Security.Cryptography.HMACSHA512(
                    System.Text.Encoding.UTF8.GetBytes(hashSecret));

            var hashBytes =
                hmac.ComputeHash(
                    System.Text.Encoding.UTF8.GetBytes(queryString));

            string secureHash =
                BitConverter.ToString(hashBytes)
                    .Replace("-", "")
                    .ToLower();

            string paymentUrl =
                $"{baseUrl}?{queryString}&vnp_SecureHash={secureHash}";

            return Redirect(paymentUrl);
        }

        [HttpGet]
        public async Task<IActionResult> PaymentCallback()
        {
            string responseCode =
                Request.Query["vnp_ResponseCode"];

            string transactionStatus =
                Request.Query["vnp_TransactionStatus"];

            string orderId =
                Request.Query["vnp_TxnRef"];

            var order =
                await _context.DonHangs
                    .FirstOrDefaultAsync(
                        x => x.MaDH == orderId);

            if (order == null)
            {
                TempData["Error"] =
                    "Không tìm thấy đơn hàng.";

                return RedirectToAction(
                    "Index",
                    "Home");
            }

            if (responseCode == "00" &&
                transactionStatus == "00")
            {
                order.TrangThai =
                    "Chờ xử lý";

                await _context.SaveChangesAsync();

                HttpContext.Session.Remove(
                    "GioHang");

                HttpContext.Session.SetInt32(
                    "CartCount",
                    0);

                TempData["Success"] =
                    "Thanh toán thành công.";

                return RedirectToAction(
                    "Success",
                    "Cart");
            }

            order.TrangThai =
                "Thanh toán thất bại";

            await _context.SaveChangesAsync();

            TempData["Error"] =
                "Thanh toán thất bại hoặc đã bị hủy.";

            return RedirectToAction(
                "OrderDetails",
                "Profile",
                new
                {
                    id = order.MaDH
                });
        }
    }
}