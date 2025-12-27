using Microsoft.AspNetCore.Mvc;
using SportsFashion.Data;
using SportsFashion.Models;
using Microsoft.AspNetCore.Http;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

public class AccountController : Controller
{
    private readonly SportsFashionContext _context;

    public AccountController(SportsFashionContext context)
    {
        _context = context;
    }

    // GET: Đăng ký
    public IActionResult Register()
    {
        return View();
    }

    // POST: Đăng ký
    [HttpPost]
    public IActionResult Register(NguoiDung user)
    {
        ModelState.Remove("DonHangs");
        ModelState.Remove("DonHang");

        if (ModelState.IsValid)
        {
            var check = _context.NguoiDungs.FirstOrDefault(s => s.Email == user.Email);
            if (check == null)
            {
                user.Quyen = "Khách hàng";
                _context.NguoiDungs.Add(user);
                _context.SaveChanges();

                TempData["Success"] = "Đăng ký thành công! Vui lòng đăng nhập.";
                return RedirectToAction("Login");
            }
            else
            {
                ViewBag.Error = "Email này đã tồn tại, vui lòng chọn email khác.";
                return View(user);
            }
        }

        ViewBag.Error = "Đăng ký thất bại. Vui lòng kiểm tra lại thông tin.";
        return View(user);
    }

    // GET: Đăng nhập
    public IActionResult Login()
    {
        return View();
    }

    // POST: Đăng nhập
    [HttpPost]
    public IActionResult Login(string email, string password)
    {
        var user = _context.NguoiDungs.FirstOrDefault(s => s.Email == email && s.MatKhau == password);
        if (user != null)
        {
            HttpContext.Session.SetString("Email", user.Email);
            HttpContext.Session.SetInt32("MaND", user.MaND);
            HttpContext.Session.SetString("TenND", user.TenND);
            HttpContext.Session.SetString("Quyen", user.Quyen);

            if (user.Quyen == "Admin") return RedirectToAction("Index", "Admin");
            return RedirectToAction("Index", "Home");
        }
        else
        {
            ViewBag.Error = "Sai thông tin đăng nhập";
            return View();
        }

        HttpContext.Session.SetInt32("MaND", user.MaND);
        return RedirectToAction("Index", "Home");
    }

    public IActionResult Logout()
    {
        HttpContext.Session.Clear();
        return RedirectToAction("Login");
    }
}