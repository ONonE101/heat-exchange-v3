using System.Diagnostics;
using HeatExchange.Web.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using HeatExchange.Web.Infrastructure;
using HeatExchange.Web.Services;
using Microsoft.AspNetCore.Mvc;

var portable = File.Exists(Path.Combine(AppContext.BaseDirectory, "portable.flag"));
if (portable) Directory.SetCurrentDirectory(AppContext.BaseDirectory);
var builder = WebApplication.CreateBuilder(args);
if (portable) builder.WebHost.UseUrls("http://127.0.0.1:0");
var folder = Directory.CreateDirectory(Path.Combine(builder.Environment.ContentRootPath, "App_Data"));
var connection = new SqliteConnectionStringBuilder
{
    DataSource = Path.Combine(folder.FullName, "HeatExchange.db"),
    ForeignKeys = true
};
builder.Services.AddDbContext<HeatDb>(options => options.UseSqlite(connection.ToString()));
builder.Services.AddDataProtection().UseEphemeralDataProtectionProvider();
builder.Services.AddIdentity<IdentityUser, IdentityRole>(options =>
{
    options.User.AllowedUserNameCharacters = null!;
    options.Password.RequiredLength = 8;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireLowercase = false;
    options.Password.RequireDigit = false;
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
}).AddEntityFrameworkStores<HeatDb>();
builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.Name = "HeatExchangeV3.Auth";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Strict;
    options.LoginPath = "/account/login";
    options.ExpireTimeSpan = TimeSpan.FromHours(4);
});
builder.Services.AddControllersWithViews(options =>
{
    options.ModelBinderProviders.Insert(0, new FlexibleDoubleBinderProvider());
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
    options.ModelBindingMessageProvider.SetMissingBindRequiredValueAccessor(_ => "Заполните это поле.");
    options.ModelBindingMessageProvider.SetValueMustBeANumberAccessor(_ => "Введите число.");
});
builder.Services.AddSingleton<HeatExchangeCalculator>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped(sp =>
{
    var user = sp.GetRequiredService<IHttpContextAccessor>().HttpContext!.User;
    var id = sp.GetRequiredService<UserManager<IdentityUser>>().GetUserId(user)
        ?? throw new UnauthorizedAccessException();
    return new CalculationRepository(sp.GetRequiredService<HeatDb>(), id);
});

var app = builder.Build();
using (var scope = app.Services.CreateScope())
    scope.ServiceProvider.GetRequiredService<HeatDb>().Database.EnsureCreated();

if (portable)
{
    app.Lifetime.ApplicationStarted.Register(() =>
    {
        var url = app.Urls.Single();
        Console.WriteLine($"Теплообмен — {url}   Для остановки нажмите Ctrl+C.");
        if (!app.Configuration.GetValue<bool>("NoBrowser"))
        {
            try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); }
            catch (Exception e) { app.Logger.LogWarning(e, "Откройте адрес в браузере вручную."); }
        }
    });
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseRequestLocalization(new RequestLocalizationOptions()
    .SetDefaultCulture("ru-RU").AddSupportedCultures("ru-RU").AddSupportedUICultures("ru-RU"));
app.UseStaticFiles();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Calculator}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();


