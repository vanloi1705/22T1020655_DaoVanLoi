using Microsoft.AspNetCore.Authentication.Cookies;

var builder = WebApplication.CreateBuilder(args);

// 1. Cấu hình ConnectionString cho BusinessLayer
SV22T1020655.BusinessLayers.Configuration.ConnectionString = builder.Configuration.GetConnectionString("LiteCommerceDB") ?? "";

// 2. Add services to the container.
builder.Services.AddControllersWithViews();

// Bổ sung: Cho phép truy cập HttpContext từ trong View để hiển thị giỏ hàng
builder.Services.AddHttpContextAccessor();

// 3. Cấu hình Authentication
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "SV22T1020655.Shop.Auth";
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.ExpireTimeSpan = TimeSpan.FromMinutes(60);
    });

// 4. Cấu hình Session (Dùng cho Giỏ hàng)
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
}

app.UseStaticFiles();
app.UseRouting();

// 5. Kích hoạt Session và Authentication
app.UseSession();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();