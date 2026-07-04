using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using SteamMatchMaker.Data;
using SteamMatchMaker.Services;

var builder = WebApplication.CreateBuilder(args);

// --- 加入這段：註冊 DbContext (依賴注入) ---
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));
// ------------------------------------------

// 1. 告訴系統我們要使用 Cookie 來記住登入狀態，並啟用 Steam 驗證
builder.Services.AddAuthentication(options =>
{
    options.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = "Steam"; // 當需要登入時，預設呼叫 Steam
})
.AddCookie(options =>
{
    options.LoginPath = "/Account/Login"; // 如果沒登入卻跑去專屬頁面，會被趕到這裡
})
.AddSteam(options =>
{
    // 告訴 Steam 警衛，去 appsettings.json 裡面把那把鑰匙拿出來用
    options.ApplicationKey = builder.Configuration["Steam:ApplicationKey"];
});

// --- 加入這行：註冊 HTTP 客戶端與 Steam API 服務 ---
builder.Services.AddHttpClient<SteamApiService>();
// -----------------------------------------------
// Add services to the container.
builder.Services.AddControllersWithViews();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();
app.UseAuthentication(); // 啟用身分驗證中介軟體 (檢查你是誰)
// ------------------------------------------------------------------
app.UseAuthorization();  // 啟用授權中介軟體 (檢查你能不能進去)
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
