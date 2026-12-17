using System.Text.Json;
using HeatExchange.Web.Data;
using HeatExchange.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HeatExchange.Web.Controllers;

[Route("account")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AccountController(UserManager<IdentityUser> users, SignInManager<IdentityUser> sessions,
    HeatDb db, IWebHostEnvironment env) : Controller
{
    [HttpGet("login")]
    public IActionResult Login() => Form(new());

    [HttpGet("register")]
    public IActionResult Register() => Form(new());

    private IActionResult Form(AccountForm form) =>
        User.Identity?.IsAuthenticated == true ? Redirect("/") : View("Form", form);

    [HttpPost("login")]
    public async Task<IActionResult> Login(AccountForm form)
    {
        if (!ModelState.IsValid) return Form(form);
        var result = await sessions.PasswordSignInAsync(form.Login, form.Password, false, true);
        if (result.Succeeded) return Redirect("/");
        ModelState.AddModelError("", result.IsLockedOut
            ? "Слишком много попыток. Повторите вход через 5 минут."
            : "Неверный логин или пароль.");
        return Form(form);
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register(AccountForm form)
    {
        if (form.Password != form.Confirmation)
            ModelState.AddModelError("", "Пароли не совпадают.");
        if (!ModelState.IsValid) return Form(form);
        var user = new IdentityUser(form.Login);
        await using var tx = await db.Database.BeginTransactionAsync();
        bool first = !await db.Users.AnyAsync();
        var result = await users.CreateAsync(user, form.Password);
        if (!result.Succeeded)
        {
            ModelState.AddModelError("", result.Errors.Any(e => e.Code == "DuplicateUserName")
                ? "Этот логин уже занят." : "Проверьте логин и пароль. В пароле нужны разные символы.");
            return Form(form);
        }
        if (first)
        {
            var json = await System.IO.File.ReadAllTextAsync(Path.Combine(env.ContentRootPath, "Data", "Baseline.json"));
            var item = JsonSerializer.Deserialize<SavedCalculation>(json, JsonSerializerOptions.Web)!;
            db.Calculations.Add(CalculationRow.From(item, user.Id));
            await db.SaveChangesAsync();
        }
        await tx.CommitAsync();
        await sessions.SignInAsync(user, false);
        return Redirect("/");
    }

    [Authorize, HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await sessions.SignOutAsync();
        return RedirectToAction(nameof(Login));
    }
}
