using System.Net;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using baithi.Data;

namespace baithi.Controllers;

public class AccountController(ExamDb db, IPasswordHasher<Staff> passwords) : Controller
{
    private bool Local => HttpContext.Connection.RemoteIpAddress is IPAddress address &&
        IPAddress.IsLoopback(address) && Request.Host.Host.ToLowerInvariant() is "localhost" or "127.0.0.1" or "[::1]";

    [AllowAnonymous, HttpGet]
    public async Task<IActionResult> Login(string? returnUrl)
    {
        if (User.Identity?.IsAuthenticated == true) return RedirectToAction("Index", "Results");
        ViewBag.Setup = Local && !await db.Staff.AnyAsync();
        ViewBag.ReturnUrl = returnUrl;
        return View();
    }

    [AllowAnonymous, HttpPost, EnableRateLimiting("login")]
    public async Task<IActionResult> Login([FromForm] string? userName, [FromForm] string? password,
        [FromForm] bool setup, [FromForm] string? confirm, string? returnUrl)
    {
        var name = userName?.Trim().ToLowerInvariant() ?? "";
        ViewBag.ReturnUrl = returnUrl;
        ViewBag.Setup = false;
        if (setup)
        {
            if (!Local) return Forbid();
            await using var transaction = await db.Database.BeginTransactionAsync();
            if (await db.Staff.AnyAsync()) return Conflict("Tài khoản cán bộ đã được thiết lập.");
            ViewBag.Setup = true;
            if (name.Length is < 3 or > 40 || password is not { Length: >= 8 and <= 128 } || password != confirm)
            {
                ModelState.AddModelError("", "Tên đăng nhập cần 3–40 ký tự. Mật khẩu cần 8–128 ký tự và phải trùng khớp.");
                return View();
            }
            var account = new Staff { UserName = name };
            account.PasswordHash = passwords.HashPassword(account, password);
            db.Staff.Add(account);
            await db.SaveChangesAsync();
            await transaction.CommitAsync();
            TempData["Success"] = "Đã tạo tài khoản. Hãy đăng nhập để quản lý điểm.";
            return RedirectToAction(nameof(Login), new { returnUrl });
        }
        var staff = await db.Staff.SingleOrDefaultAsync(s => s.UserName == name);
        if (staff == null || password is not { Length: > 0 and <= 128 } ||
            passwords.VerifyHashedPassword(staff, staff.PasswordHash, password) == PasswordVerificationResult.Failed)
        {
            ModelState.AddModelError("", "Tên đăng nhập hoặc mật khẩu không đúng.");
            return View();
        }
        var identity = new ClaimsIdentity([new Claim(ClaimTypes.Name, staff.UserName), new Claim("staff", staff.Id.ToString())],
            CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(new ClaimsPrincipal(identity));
        return Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl) : RedirectToAction("Index", "Results");
    }

    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        HttpContext.Session.Clear();
        await HttpContext.SignOutAsync();
        return RedirectToAction("Index", "Lookup");
    }
}
