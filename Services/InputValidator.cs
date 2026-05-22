using System.Text.RegularExpressions;

namespace LirikaClinic.Services;

public static partial class InputValidator
{
    public const decimal MaxPrice = 100000m;
    public const int MinDuration = 5;
    public const int MaxDuration = 480;

    [GeneratedRegex(@"^[A-Za-zА-Яа-яЁё][A-Za-zА-Яа-яЁё\s\-'\.]{1,99}$")]
    private static partial Regex NameRegex();

    [GeneratedRegex(@"^\+?[\d\s\-\(\)]{7,20}$")]
    private static partial Regex PhoneRegex();

    public static string? FullName(string? value)
    {
        var v = (value ?? string.Empty).Trim();
        if (v.Length == 0) return "Укажите ФИО.";
        if (v.Length < 2) return "ФИО слишком короткое.";
        if (v.Length > 100) return "ФИО не должно превышать 100 символов.";
        if (!NameRegex().IsMatch(v)) return "ФИО может содержать только буквы, пробел, дефис и апостроф.";
        return null;
    }

    public static string? Phone(string? value, bool required = true)
    {
        var v = (value ?? string.Empty).Trim();
        if (v.Length == 0) return required ? "Укажите телефон." : null;
        if (!PhoneRegex().IsMatch(v)) return "Некорректный формат телефона (допустимы цифры, +, пробел, дефис, скобки).";
        return null;
    }

    public static string? Address(string? value, bool required = true)
    {
        var v = (value ?? string.Empty).Trim();
        if (v.Length == 0) return required ? "Укажите адрес." : null;
        if (v.Length < 3) return "Адрес слишком короткий.";
        if (v.Length > 200) return "Адрес не должен превышать 200 символов.";
        return null;
    }

    public static string? Gender(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? "Выберите пол." : null;
    }

    public static string? BirthDate(DateOnly? value)
    {
        if (value is not DateOnly d) return "Укажите дату рождения.";
        var today = DateOnly.FromDateTime(DateTime.Today);
        if (d > today) return "Дата рождения не может быть в будущем.";
        if (d < today.AddYears(-120)) return "Проверьте дату рождения.";
        return null;
    }

    public static string? ServiceName(string? value)
    {
        var v = (value ?? string.Empty).Trim();
        if (v.Length == 0) return "Укажите наименование услуги.";
        if (v.Length < 2) return "Наименование слишком короткое.";
        if (v.Length > 200) return "Наименование не должно превышать 200 символов.";
        return null;
    }

    public static string? Description(string? value)
    {
        var v = (value ?? string.Empty).Trim();
        if (v.Length > 500) return "Описание не должно превышать 500 символов.";
        return null;
    }

    public static string? Price(decimal value)
    {
        if (value <= 0) return "Стоимость должна быть больше нуля.";
        if (value > MaxPrice) return $"Стоимость не должна превышать {MaxPrice:0} BYN.";
        return null;
    }

    public static string? Duration(int value)
    {
        if (value < MinDuration) return $"Длительность должна быть не менее {MinDuration} минут.";
        if (value > MaxDuration) return $"Длительность не должна превышать {MaxDuration} минут.";
        return null;
    }

    public static string? First(params string?[] errors)
    {
        foreach (var e in errors)
            if (e is not null) return e;
        return null;
    }
}
