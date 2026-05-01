using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using NguyenHoangPhuocLoc_Baocao_VongTay.Models;
using NguyenHoangPhuocLoc_Baocao_VongTay.Services;

var builder = WebApplication.CreateBuilder(args);

// 1. Thêm Controllers và Views
builder.Services.AddControllersWithViews();

// 2. Đăng ký Database Context
builder.Services.AddDbContext<QuanLyBanVongDeoTayContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// 3. Đăng ký Email Service
builder.Services.AddScoped<EmailService>();

// --- QUAN TRỌNG: Cấp quyền cho View truy cập Session ---
builder.Services.AddHttpContextAccessor();

// 4. Đăng ký Session (Dùng cho OTP và Giỏ hàng)
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});
builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.Name = "StoreVongTayAuth"; // Đặt tên riêng cho dễ quản lý
    options.LoginPath = "/Account/Login";
    options.LogoutPath = "/Account/Logout";
    options.AccessDeniedPath = "/Account/AccessDenied";
    
    // Ép trình duyệt luôn giữ Cookie khi chuyển hướng nội bộ
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.HttpOnly = true;
    options.ExpireTimeSpan = TimeSpan.FromDays(7); // Cho đăng nhập hẳn 7 ngày luôn
});
// 5. Cấu hình Cookie Authentication
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.ExpireTimeSpan = TimeSpan.FromDays(7); 
    });

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles(); 

app.UseRouting();

// THỨ TỰ BẮT BUỘC
app.UseSession();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();