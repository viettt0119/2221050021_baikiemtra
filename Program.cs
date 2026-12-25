using Microsoft.AspNetCore.Identity;
using baithi.Data;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.RateLimiting;
using System.Threading.RateLimiting;

// HTML type=number và ngày ISO dùng dấu chấm, không phụ thuộc thiết lập Windows.
System.Globalization.CultureInfo.DefaultThreadCurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddScoped<baithi.Services.ResultQuery>();
builder.Services.AddScoped<baithi.Services.ImportService>();
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(o =>
{
    o.Cookie.Name = "HUMG.Batch";
    o.Cookie.SameSite = SameSiteMode.Strict;
    o.IdleTimeout = TimeSpan.FromMinutes(10);
});
builder.Logging.ClearProviders().AddConsole();
builder.Services.AddScoped<IPasswordHasher<Staff>, PasswordHasher<Staff>>();
var demo = builder.Configuration.GetValue("SeedDemo", true);
var directory = Path.Combine(builder.Environment.ContentRootPath, "App_Data");
Directory.CreateDirectory(directory);
var database = Path.Combine(directory, demo ? "demo.db" : "humg.db");
builder.Services.AddDbContext<ExamDb>(options => options.UseSqlite(
    builder.Configuration.GetConnectionString("HUMG") ?? $"Data Source={database};Foreign Keys=True"));
builder.Services.AddControllersWithViews(options =>
{
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
    options.ModelBinderProviders.Insert(0, new baithi.Models.ScoreBinder());
    options.ModelBindingMessageProvider.SetValueMustNotBeNullAccessor(_ => "Vui lòng nhập giá trị.");
    options.ModelBindingMessageProvider.SetAttemptedValueIsInvalidAccessor((_, field) => $"{field} không hợp lệ.");
    options.ModelBindingMessageProvider.SetValueMustBeANumberAccessor(field => $"{field} phải là số.");
});
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(o =>
{
    o.Cookie.Name = "HUMG.Staff";
    o.Cookie.SameSite = SameSiteMode.Strict;
    o.LoginPath = "/Account/Login";
    o.ExpireTimeSpan = TimeSpan.FromHours(4);
    o.SlidingExpiration = false;
    o.Events.OnValidatePrincipal = async ctx =>
    {
        var db = ctx.HttpContext.RequestServices.GetRequiredService<ExamDb>();
        var id = ctx.Principal?.FindFirst("staff")?.Value;
        if (!Guid.TryParse(id, out var key) || !await db.Staff.AnyAsync(s => s.Id == key))
            ctx.RejectPrincipal();
    };
});
builder.Services.AddAuthorization(options => options.FallbackPolicy =
    new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = 429;
    o.AddFixedWindowLimiter("lookup", options =>
    {
        options.PermitLimit = 60;
        options.Window = TimeSpan.FromMinutes(1);
    });
    o.AddFixedWindowLimiter("login", options =>
    {
        options.PermitLimit = 8;
        options.Window = TimeSpan.FromMinutes(1);
        options.QueueLimit = 0;
    });
});

var app = builder.Build();
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ExamDb>();
    await db.Database.MigrateAsync();
    if (demo) await DemoData.InitializeAsync(db);
}
if (!app.Environment.IsDevelopment()) app.UseExceptionHandler("/Home/Error");

app.UseStaticFiles();
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.Use(async (context, next) =>
{
    context.Response.Headers.CacheControl = "no-store";
    await next();
});
app.UseAuthorization();
app.UseSession();
app.MapControllerRoute("default", "{controller=Lookup}/{action=Index}/{id?}");
app.Run();
