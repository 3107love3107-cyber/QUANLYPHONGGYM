using System.Text.RegularExpressions;
using GymPro.Domain.Exceptions;

namespace GymPro.Business.Services;

internal static class Validation
{
    private static readonly Regex PhoneRegex = new(@"^0\d{9,10}$", RegexOptions.Compiled);
    private static readonly Regex EmailRegex = new(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private static readonly Regex PackageCodeRegex = new(@"^[A-Z0-9_-]{2,20}$", RegexOptions.Compiled);

    public static string NormalizePhone(string? phone)
    {
        var raw = (phone ?? string.Empty).Trim().Replace(" ", string.Empty).Replace(".", string.Empty).Replace("-", string.Empty);
        if (!PhoneRegex.IsMatch(raw))
            throw new BusinessException("Số điện thoại phải gồm 10-11 chữ số và bắt đầu bằng 0.", "Phone");
        return raw;
    }

    public static string? ValidateEmail(string? email, string field = "Email")
    {
        if (string.IsNullOrWhiteSpace(email)) return null;
        var trimmed = email.Trim();
        if (trimmed.Length > 100 || !EmailRegex.IsMatch(trimmed))
            throw new BusinessException("Email không đúng định dạng (ví dụ: ten@email.com).", field);
        return trimmed;
    }

    public static int Age(DateTime dateOfBirth, DateTime today)
    {
        var age = today.Year - dateOfBirth.Year;
        if (dateOfBirth.Date > today.AddYears(-age)) age--;
        return age;
    }

    public static string ValidatePackageCode(string? code)
    {
        var normalized = (code ?? string.Empty).Trim().ToUpperInvariant();
        if (!PackageCodeRegex.IsMatch(normalized))
            throw new BusinessException("Mã gói chỉ gồm chữ cái, chữ số, dấu gạch (2-20 ký tự). Ví dụ: GYM01.", "PackageCode");
        return normalized;
    }
}
