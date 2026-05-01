using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using NguyenHoangPhuocLoc_Baocao_VongTay.Models;
using NguyenHoangPhuocLoc_Baocao_VongTay.Models.ViewModels;
using NguyenHoangPhuocLoc_Baocao_VongTay.Services;
using Microsoft.AspNetCore.Authorization;
using System.Net;
using System.Net.Mail;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BCrypt.Net;

namespace NguyenHoangPhuocLoc_Baocao_VongTay.Controllers
{
    public class AccountController : Controller
    {
        private readonly QuanLyBanVongDeoTayContext _context;
        private readonly EmailService _emailService;

        public AccountController(QuanLyBanVongDeoTayContext context, EmailService emailService)
        {
            _context = context;
            _emailService = emailService;
        }

        // ==========================================
        // 1. ĐĂNG KÝ (Giao diện & Xử lý)
        // ==========================================
        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Register(RegisterVM model)
        {
            if (!ModelState.IsValid) 
            {
                return View(model);
            }

            var checkUser = _context.Users.FirstOrDefault(u => u.Email == model.Email || u.Username == model.Username);
            if (checkUser != null)
            {
                ModelState.AddModelError("", "Email hoặc Tên tài khoản đã tồn tại!");
                return View(model);
            }

            Random rand = new Random();
            string otp = rand.Next(100000, 999999).ToString();

            HttpContext.Session.SetString("TempUsername", model.Username);
            HttpContext.Session.SetString("TempEmail", model.Email);
            HttpContext.Session.SetString("TempFullName", model.FullName);
            HttpContext.Session.SetString("TempPhone", model.Phone);
            HttpContext.Session.SetString("TempPassword", model.Password);
            HttpContext.Session.SetString("OTP", otp);

            try {
                await _emailService.SendOtpEmailAsync(model.Email, otp);
                return RedirectToAction("VerifyOTP");
            }
            catch (Exception ex) {
                ModelState.AddModelError("", "Lỗi gửi mail: " + ex.Message);
                return View(model);
            }
        }

        // ==========================================
        // 2. XÁC THỰC OTP
        // ==========================================
        [HttpGet]
        public IActionResult VerifyOTP()
        {
            if (HttpContext.Session.GetString("OTP") == null) return RedirectToAction("Login");
            return View();
        }

        [HttpPost]
        public IActionResult VerifyOTP(string otpInput)
        {
            string sessionOtp = HttpContext.Session.GetString("OTP");

            if (otpInput == sessionOtp)
            {
                if (HttpContext.Session.GetInt32("ResetUserId") != null)
                {
                    HttpContext.Session.SetString("OTPVerified", "true");
                    return RedirectToAction("ResetPassword");
                }

                var newUser = new User
                {
                    Username = HttpContext.Session.GetString("TempUsername"),
                    Email = HttpContext.Session.GetString("TempEmail"),
                    FullName = HttpContext.Session.GetString("TempFullName"),
                    Phone = HttpContext.Session.GetString("TempPhone"),
                    // Mã hóa mật khẩu khi đăng ký bằng BCrypt
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword(HttpContext.Session.GetString("TempPassword")),
                    RoleId = 2,
                    IsActive = true
                };

                _context.Users.Add(newUser);
                _context.SaveChanges();

                HttpContext.Session.Remove("OTP");
                TempData["Success"] = "Đăng ký thành công! Vui lòng đăng nhập.";
                return RedirectToAction("Login");
            }

            ViewBag.Error = "Mã OTP không chính xác!";
            return View();
        }

        // ==========================================
        // 3. ĐĂNG NHẬP
        // ==========================================
        [HttpGet]
        public IActionResult Login()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Login(LoginVM model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = await _context.Users
                .Include(u => u.Role)
                .FirstOrDefaultAsync(u => u.Email == model.Username || u.Username == model.Username);

            if (user != null && user.IsActive == true)
            {
                bool isPasswordCorrect = false;

                try 
                {
                    // Thử kiểm tra bằng chuẩn BCrypt mới
                    isPasswordCorrect = BCrypt.Net.BCrypt.Verify(model.Password, user.PasswordHash);
                }
                catch (BCrypt.Net.SaltParseException)
                {
                    // NẾU BẮT ĐƯỢC LỖI NÀY -> ĐÂY LÀ MẬT KHẨU CŨ CHƯA MÃ HÓA
                    if (user.PasswordHash == model.Password) 
                    {
                        isPasswordCorrect = true;
                        
                        // Hệ thống tự động nâng cấp (băm) mật khẩu cũ này lại và lưu vào DB
                        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(model.Password);
                        _context.Update(user);
                        await _context.SaveChangesAsync();
                    }
                }

                // Nếu mật khẩu đúng (dù là dạng cũ hay mới)
                if (isPasswordCorrect)
                {
                    var claims = new List<Claim>
                    {
                        new Claim(ClaimTypes.NameIdentifier, user.UserId.ToString()),
                        new Claim(ClaimTypes.Name, user.FullName ?? ""),
                        new Claim(ClaimTypes.Email, user.Email ?? ""),
                        new Claim(ClaimTypes.Role, user.Role.RoleName)
                    };

                    var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
                    var authProperties = new AuthenticationProperties { IsPersistent = model.RememberMe };
                    
                    await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(claimsIdentity), authProperties);

                    if (user.Role.RoleName == "Admin")
                    {
                        return RedirectToAction("Index", "Admin");
                    }
                    else
                    {
                        return RedirectToAction("Index", "Home");
                    }
                }
            }

            ModelState.AddModelError(string.Empty, "Tài khoản hoặc Mật khẩu không chính xác!");
            return View(model);
        }

        // ==========================================
        // 4. QUÊN MẬT KHẨU
        // ==========================================
        [HttpGet]
        public IActionResult ForgotPassword()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ForgotPassword(string username, string email)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == username && u.Email == email);
            
            if (user != null)
            {
                Random rand = new Random();
                string otp = rand.Next(100000, 999999).ToString();

                HttpContext.Session.SetString("OTP", otp);
                HttpContext.Session.SetInt32("ResetUserId", user.UserId);

                try
                {
                    string fromEmail = "jaytloc1@gmail.com"; 
                    string appPassword = "fzdupbcswcmkyais"; 

                    var smtp = new SmtpClient
                    {
                        Host = "smtp.gmail.com",
                        Port = 587,
                        EnableSsl = true,
                        DeliveryMethod = SmtpDeliveryMethod.Network,
                        UseDefaultCredentials = false,
                        Credentials = new NetworkCredential(fromEmail, appPassword)
                    };

                    var message = new MailMessage(new MailAddress(fromEmail, "Store Vòng Tay"), new MailAddress(email))
                    {
                        Subject = "Mã OTP Khôi Phục Mật Khẩu",
                        Body = $"<div style='font-family: Arial; padding: 20px; border: 1px solid #ddd; border-radius: 10px; max-width: 500px;'>" +
                               $"<h2 style='color: #9b3f26;'>Khôi Phục Mật Khẩu</h2>" +
                               $"<p>Chào {user.FullName},</p>" +
                               $"<p>Bạn vừa yêu cầu đặt lại mật khẩu. Mã OTP của bạn là:</p>" +
                               $"<h1 style='color: #ffac0a; letter-spacing: 5px; text-align: center; padding: 10px; background: #f6f3ee; border-radius: 5px;'>{otp}</h1>" +
                               $"<p style='color: red; font-size: 12px;'>Vui lòng không chia sẻ mã này cho bất kỳ ai.</p>" +
                               $"</div>",
                        IsBodyHtml = true
                    };

                    await smtp.SendMailAsync(message);
                    return RedirectToAction("VerifyOTP");
                }
                catch (Exception ex)
                {
                    ViewBag.Error = "Lỗi khi gửi email: " + ex.Message;
                    return View();
                }
            }

            ViewBag.Error = "Tên đăng nhập hoặc Email không chính xác.";
            return View();
        }

        [HttpGet]
        public IActionResult ResetPassword()
        {
            if (HttpContext.Session.GetString("OTPVerified") != "true") return RedirectToAction("Login");
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(string newPassword, string confirmPassword)
        {
            if (HttpContext.Session.GetString("OTPVerified") != "true") return RedirectToAction("Login");
            
            int? userId = HttpContext.Session.GetInt32("ResetUserId");

            if (newPassword != confirmPassword)
            {
                ViewBag.Error = "Mật khẩu xác nhận không trùng khớp.";
                return View();
            }

            var user = await _context.Users.FindAsync(userId);
            if (user != null)
            {
                // Mã hóa mật khẩu khi đặt lại bằng BCrypt
                user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(newPassword); 
                _context.Update(user);
                await _context.SaveChangesAsync();

                HttpContext.Session.Remove("OTP");
                HttpContext.Session.Remove("OTPVerified");
                HttpContext.Session.Remove("ResetUserId");

                TempData["Success"] = "Khôi phục mật khẩu thành công! Đăng nhập ngay.";
                return RedirectToAction("Login");
            }

            return RedirectToAction("Login");
        }

        // ==========================================
        // 5. ĐỔI MẬT KHẨU (Khi đã đăng nhập)
        // ==========================================
        [HttpGet]
        [Authorize]
        public IActionResult ChangePassword()
        {
            return View();
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(string oldPassword, string newPassword, string confirmPassword)
        {
            var userName = User.Identity.Name;
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == userName || u.Email == userName || u.FullName == userName);

            if (user == null) return RedirectToAction("Login");

            // Dùng BCrypt.Verify để kiểm tra mật khẩu cũ
            if (!BCrypt.Net.BCrypt.Verify(oldPassword, user.PasswordHash)) 
            {
                ViewBag.Error = "Mật khẩu hiện tại không chính xác.";
                return View();
            }

            if (newPassword != confirmPassword)
            {
                ViewBag.Error = "Mật khẩu xác nhận không khớp.";
                return View();
            }

            // Mã hóa mật khẩu mới trước khi lưu bằng BCrypt
            user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(newPassword); 
            _context.Update(user);
            await _context.SaveChangesAsync();

            ViewBag.Success = "Đổi mật khẩu thành công! Lần đăng nhập sau hãy dùng mật khẩu mới này nhé.";
            return View();
        }

        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            HttpContext.Session.Clear();
            return RedirectToAction("Index", "Home");
        }

        public IActionResult AccessDenied()
        {
            return View();
        }
    }
}