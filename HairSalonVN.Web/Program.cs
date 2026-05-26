using HairSalonVN.Web.Services;

var builder = WebApplication.CreateBuilder(args);

// ── 1. MVC Core ──────────────────────────────────────────────────
builder.Services.AddControllersWithViews();
builder.Services.AddResponseCompression(o => o.EnableForHttps = true);
builder.Services.AddMemoryCache();

// ── 2. Session (lưu JWT token) ───────────────────────────────────
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(opt =>
{
    opt.IdleTimeout = TimeSpan.FromMinutes(30);
    opt.Cookie.HttpOnly = true;
    opt.Cookie.IsEssential = true;
    opt.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
    opt.Cookie.Name = ".HairSalon.Session";
});

// ── 3. IHttpContextAccessor (dùng trong ApiClientBase) ──────────
builder.Services.AddHttpContextAccessor();

// ── 4. Typed HttpClient Services ────────────────────────────────
var apiBase = builder.Configuration["ApiSettings:BaseUrl"]!;

builder.Services.AddHttpClient<AuthApiService>(c =>
{
    c.BaseAddress = new Uri(apiBase);
    c.Timeout = TimeSpan.FromSeconds(30);
});
builder.Services.AddHttpClient<BookingApiService>(c =>
{
    c.BaseAddress = new Uri(apiBase);
    c.Timeout = TimeSpan.FromSeconds(30);
});
builder.Services.AddHttpClient<ServiceApiService>(c =>
{
    c.BaseAddress = new Uri(apiBase);
    c.Timeout = TimeSpan.FromSeconds(30);
});
builder.Services.AddHttpClient<ReviewApiService>(c =>
{
    c.BaseAddress = new Uri(apiBase);
    c.Timeout = TimeSpan.FromSeconds(30);
});
builder.Services.AddHttpClient<PaymentApiService>(c =>
{
    c.BaseAddress = new Uri(apiBase);
    c.Timeout = TimeSpan.FromSeconds(30);
});
builder.Services.AddHttpClient<StaffApiService>(c =>
{
    c.BaseAddress = new Uri(apiBase);
    c.Timeout = TimeSpan.FromSeconds(30);
});

var app = builder.Build();

// ── Pipeline ─────────────────────────────────────────────────────
if (!app.Environment.IsDevelopment())
    app.UseExceptionHandler("/Home/Error");
app.UseHttpsRedirection();
app.UseResponseCompression();
app.UseStaticFiles();
app.UseRouting();
app.UseSession();          // Phải trước MapControllerRoute
app.UseAuthorization();
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");
app.Run();
