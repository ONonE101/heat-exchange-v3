using System.ComponentModel.DataAnnotations;

namespace HeatExchange.Web.Models;

public sealed class AccountForm
{
    [Required(ErrorMessage = "Введите логин.")]
    [RegularExpression(@"^[a-zA-Zа-яА-ЯёЁ0-9._-]{3,32}$", ErrorMessage = "Логин должен содержать от 3 до 32 букв, цифр или знаков . _ -")]
    public string Login { get; set; } = "";

    [Required(ErrorMessage = "Введите пароль.")]
    [StringLength(128, MinimumLength = 8, ErrorMessage = "Введите от 8 до 128 символов.")]
    public string Password { get; set; } = "";

    public string? Confirmation { get; set; }
}
