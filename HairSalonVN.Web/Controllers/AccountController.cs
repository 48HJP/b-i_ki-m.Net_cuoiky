using HairSalonVN.Web.Helpers;
using HairSalonVN.Web.Models.Auth;
using HairSalonVN.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace HairSalonVN.Web.Controllers
{
    public class AccountController : Controller
    {
        private readonly AuthApiService _auth;
        public AccountController(AuthApiService auth) => _auth = auth;

        // ── GET /Account/Login ────────────────────────────────────
        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            if (!string.IsNullOrEmpty(
                HttpContext.Session.GetString("AccessToken")))
                return RedirectToAction("Index", "Home");
            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        // ── POST /Account/Login ───────────────────────────────────
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(
            LoginViewModel vm, string? returnUrl = null)
        {
            if (!ModelState.IsValid) return View(vm);

            var result = await _auth.LoginAsync(vm.Email, vm.Password);
            if (result?.Success != true)
            {
                ModelState.AddModelError("",
                    result?.Errors.FirstOrDefault()
                    ?? "Đăng nhập thất bại");
                return View(vm);
            }

            // Lưu token vào Session
            HttpContext.Session.SetString("AccessToken",
                result.Data!.AccessToken);
            HttpContext.Session.SetString("RefreshToken",
                result.Data.RefreshToken);
            HttpContext.Session.SetString("UserRole",
                result.Data.Role);
            HttpContext.Session.SetString("UserName",
                result.Data.FullName);

            TempData["Success"] = $"Chào mừng, {result.Data.FullName}!";

            // Redirect theo role
            return Redirect(result.Data.Role switch
            {
                "Admin" => "/Admin",
                "Staff" => "/Staff",
                _ => returnUrl ?? "/"
            });
        }

        // ── GET /Account/Register ─────────────────────────────────
        [HttpGet]
        public IActionResult Register() => View();

        // ── POST /Account/Register ────────────────────────────────
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel vm)
        {
            if (!ModelState.IsValid) return View(vm);

            var result = await _auth.RegisterAsync(vm);
            if (result?.Success != true)
            {
                foreach (var err in result?.Errors ?? new())
                    ModelState.AddModelError("", err);
                return View(vm);
            }

            // Auto-login sau khi đăng ký
            HttpContext.Session.SetString("AccessToken",
                result.Data!.AccessToken);
            HttpContext.Session.SetString("RefreshToken",
                result.Data.RefreshToken);
            HttpContext.Session.SetString("UserRole", result.Data.Role);
            HttpContext.Session.SetString("UserName", result.Data.FullName);

            TempData["Success"] = "Đăng ký thành công! Chào mừng bạn.";
            return RedirectToAction("Index", "Home");
        }

        // ── GET /Account/Profile ──────────────────────────────────
        [HttpGet]
        public async Task<IActionResult> Profile()
        {
            if (!SessionAuth.IsLoggedIn(HttpContext))
                return RedirectToAction("Login", new { returnUrl = "/Account/Profile" });

            var result = await _auth.GetMeAsync();
            if (result?.Success != true || result.Data is null)
            {
                TempData["Error"] = result?.Errors?.FirstOrDefault() ?? "Không tải được hồ sơ";
                return RedirectToAction("Index", "Home");
            }

            var vm = new ProfileViewModel
            {
                Id = result.Data.Id,
                FullName = result.Data.FullName,
                Email = result.Data.Email,
                Phone = result.Data.Phone ?? "",
                Role = result.Data.Role
            };

            ViewBag.DashboardRole = result.Data.Role == "Admin" ? "Admin"
                : result.Data.Role == "Staff" ? "Staff" : "Customer";
            ViewBag.ActiveMenu = "profile";
            return View(vm);
        }

        // ── POST /Account/Logout ──────────────────────────────────
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            var rt = HttpContext.Session.GetString("RefreshToken");
            if (!string.IsNullOrEmpty(rt))
                await _auth.LogoutAsync(rt);
            HttpContext.Session.Clear();
            return RedirectToAction("Login");
        }
    }

}
