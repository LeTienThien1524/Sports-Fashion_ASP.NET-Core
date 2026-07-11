using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SportsFashion.Data;
using SportsFashion.Models;
using System.Security.Claims;

namespace SportsFashion.Controllers
{
    public class AccountController : Controller
    {
        private readonly SportsFashionContext _context;
        private readonly PasswordHasher<NguoiDung> _passwordHasher;

        public AccountController(SportsFashionContext context)
        {
            _context = context;
            _passwordHasher = new PasswordHasher<NguoiDung>();
        }

        #region Register

        [HttpGet]
        public IActionResult Register()
        {
            if (User.Identity!.IsAuthenticated)
                return RedirectToAction("Index", "Home");

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(NguoiDung model)
        {
            ModelState.Remove(nameof(model.DonHangs));
            ModelState.Remove(nameof(model.Quyen));

            if (!ModelState.IsValid)
                return View(model);

            bool emailExists = await _context.NguoiDungs
                .AnyAsync(x => x.Email == model.Email);

            if (emailExists)
            {
                ModelState.AddModelError("Email", "Email này đã được đăng ký trong hệ thống.");
                return View(model);
            }

            model.Quyen = "Khách hàng";
            model.MatKhau = _passwordHasher.HashPassword(model, model.MatKhau);

            _context.NguoiDungs.Add(model);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Đăng ký tài khoản thành công! Vui lòng đăng nhập.";
            return RedirectToAction(nameof(Login));
        }

        #endregion

        #region Login

        [HttpGet]
        public IActionResult Login()
        {
            if (User.Identity!.IsAuthenticated)
                return RedirectToAction("Index", "Home");

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(string email, string password)
        {
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            {
                ViewBag.Error = "Vui lòng điền đầy đủ Email và Mật khẩu.";
                return View();
            }

            var user = await _context.NguoiDungs
                .FirstOrDefaultAsync(x => x.Email == email);

            if (user == null)
            {
                ViewBag.Error = "Tài khoản Email hoặc mật khẩu không chính xác.";
                return View();
            }

            var verifyResult = _passwordHasher.VerifyHashedPassword(
                user,
                user.MatKhau,
                password);

            if (verifyResult == PasswordVerificationResult.Failed)
            {
                ViewBag.Error = "Tài khoản Email hoặc mật khẩu không chính xác.";
                return View();
            }

            await SignInUser(user);

            if (user.Quyen == "Admin")
                return RedirectToAction("Index", "Admin");

            return RedirectToAction("Index", "Home");
        }

        #endregion

        #region Logout

        public async Task<IActionResult> Logout()
        {
            HttpContext.Session.Clear();
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction(nameof(Login));
        }

        #endregion

        #region Google Login

        public IActionResult GoogleLogin()
        {
            var properties = new AuthenticationProperties
            {
                RedirectUri = Url.Action(nameof(GoogleResponse))
            };

            return Challenge(properties, GoogleDefaults.AuthenticationScheme);
        }

        public async Task<IActionResult> GoogleResponse()
        {
            var authenticateResult = await HttpContext.AuthenticateAsync(CookieAuthenticationDefaults.AuthenticationScheme);

            if (!authenticateResult.Succeeded || authenticateResult.Principal == null)
            {
                TempData["Error"] = "Đăng nhập bằng tài khoản Google thất bại.";
                return RedirectToAction(nameof(Login));
            }

            var email = authenticateResult.Principal.FindFirstValue(ClaimTypes.Email);
            var name = authenticateResult.Principal.FindFirstValue(ClaimTypes.Name);

            if (string.IsNullOrEmpty(email))
            {
                TempData["Error"] = "Hệ thống không thể lấy thông tin Email từ tài khoản Google của bạn.";
                return RedirectToAction(nameof(Login));
            }

            var user = await _context.NguoiDungs
                .FirstOrDefaultAsync(x => x.Email == email);

            if (user == null)
            {
                user = new NguoiDung
                {
                    TenND = name ?? email,
                    Email = email,
                    MatKhau = Guid.NewGuid().ToString(),
                    Quyen = "Khách hàng"
                };

                _context.NguoiDungs.Add(user);
                await _context.SaveChangesAsync();
            }

            await SignInUser(user);

            return RedirectToAction("Index", "Home");
        }

        #endregion

        #region Helper

        private async Task SignInUser(NguoiDung user)
        {
            HttpContext.Session.SetInt32("MaND", user.MaND);
            HttpContext.Session.SetString("TenND", user.TenND);
            HttpContext.Session.SetString("Email", user.Email);
            HttpContext.Session.SetString("Quyen", user.Quyen);

            // =======================================================================
            // ĐÃ BỔ SUNG: Tự động đếm số dòng (mặt hàng khác nhau) đang chờ đặt trong DB
            // =======================================================================
            var dbCartCount = await _context.GioHangs
                .Where(x => x.MaND == user.MaND && x.TrangThai == "Chưa đặt hàng")
                .SelectMany(x => x.ChiTietGioHangs)
                .CountAsync();

            HttpContext.Session.SetInt32("CartCount", dbCartCount);
            // =======================================================================

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.MaND.ToString()),
                new Claim(ClaimTypes.Name, user.TenND),
                new Claim(ClaimTypes.Email, user.Email),
                new Claim(ClaimTypes.Role, user.Quyen)
            };

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var principal = new ClaimsPrincipal(identity);

            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal);
        }

        #endregion
    }
}