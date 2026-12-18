using _4_Semester_Web_Shop.Security;
using _4th_Semester_Lib.Model;
using _4th_Semester_Lib.Repositories;
using _4th_Semester_Lib.Repositories.Interfaces;
using _4th_Semester_Lib.Security;
using _4th_Semester_Lib.Services;
using _4th_Semester_Lib.Services.Interfaces;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using System.Globalization;


var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorPages(options =>
    options.Conventions.AuthorizeFolder("/Admin", AuthorizationPolicies.AdminOnly));

builder.Services.AddAuthorization(options =>
    options.AddPolicy(AuthorizationPolicies.AdminOnly, policy => policy.RequireRole(Roles.Admin)));


var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "Connection string 'DefaultConnection' not found. Set it with User Secrets.");
var csb = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(connectionString);
Console.WriteLine($"DB user: '{csb.UserID}', integrated: {csb.IntegratedSecurity}");

var lockout = builder.Configuration.GetSection("Lockout").Get<LockoutPolicy>() ?? new LockoutPolicy();
var passwordPolicy = builder.Configuration.GetSection("PasswordPolicy").Get<PasswordPolicy>() ?? new PasswordPolicy();

builder.Services.AddSingleton(lockout);
builder.Services.AddSingleton(passwordPolicy);
builder.Services.AddSingleton<PasswordValidator>();
builder.Services.AddSingleton<IPasswordHasher, Argon2PasswordHasher>();
builder.Services.AddSingleton<IUserRepository>(_ => new UserRepository(connectionString));
builder.Services.AddSingleton<IUserService, UserService>();
builder.Services.AddSingleton<IProductRepository>(_ => new ProductRepository(connectionString));
builder.Services.AddSingleton<ICartRepository>(_ => new CartRepository(connectionString));
builder.Services.AddSingleton<IProductService, ProductService>();
builder.Services.AddSingleton<ICartService, CartService>(); 
builder.Services.AddSingleton<IOrderRepository>(_ => new OrderRepository(connectionString));
builder.Services.AddSingleton<IOrderService, OrderService>();
builder.Services.AddSingleton<IAuditRepository>(_ => new AuditRepository(connectionString));
builder.Services.AddSingleton<IProductAdminService, ProductAdminService>();

builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.Cookie.Name = "WebShop.Auth";
        options.Cookie.HttpOnly = true;                          // not readable by JavaScript
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always; // HTTPS only
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
        options.SlidingExpiration = true;
    });

var app = builder.Build();

var cultures = new[] { new CultureInfo("en-US") };
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture("en-US"),
    SupportedCultures = cultures,
    SupportedUICultures = cultures
});

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();
app.MapRazorPages()
   .WithStaticAssets();

app.Run();
