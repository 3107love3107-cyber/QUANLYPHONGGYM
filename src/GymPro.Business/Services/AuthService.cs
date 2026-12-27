using GymPro.Business.Security;
using GymPro.Domain.Abstractions;
using GymPro.Domain.Exceptions;
using GymPro.Domain.Models;

namespace GymPro.Business.Services;

public sealed class AuthService
{
    /// <summary>Số lần nhập sai liên tiếp trước khi tạm khóa tài khoản.</summary>
    public const int MaxFailedAttempts = 5;
    /// <summary>Thời gian tạm khóa (phút) khi nhập sai quá số lần cho phép.</summary>
    public const int LockoutMinutes = 15;

    private readonly IUserRepository _users;

    public AuthService(IUserRepository users) => _users = users;

    public User Login(string username, string password)
    {
        if (string.IsNullOrWhiteSpace(username))
            throw new BusinessException("Vui lòng nhập tên đăng nhập.", "Username");
        if (string.IsNullOrWhiteSpace(password))
            throw new BusinessException("Vui lòng nhập mật khẩu.", "Password");

        var record = _users.GetAuthByUsername(username.Trim());
        if (record is null || !record.User.IsActive)
            throw new BusinessException("Tên đăng nhập hoặc mật khẩu không đúng.", "Password");

        var now = DateTime.Now;
        if (record.LockoutUntil.HasValue && record.LockoutUntil.Value > now)
        {
            var minutes = Math.Max(1, (int)Math.Ceiling((record.LockoutUntil.Value - now).TotalMinutes));
            throw new BusinessException(
                $"Tài khoản đang tạm khóa do nhập sai mật khẩu quá {MaxFailedAttempts} lần. Vui lòng thử lại sau {minutes} phút.",
                "Password");
        }

        if (!PasswordHasher.Verify(password, record.PasswordHash))
        {
            var state = _users.RecordLoginFailure(record.User.UserId, MaxFailedAttempts, LockoutMinutes);
            if (state.LockoutUntil.HasValue && state.LockoutUntil.Value > now)
            {
                throw new BusinessException(
                    $"Đã nhập sai mật khẩu {MaxFailedAttempts} lần. Tài khoản bị tạm khóa {LockoutMinutes} phút.",
                    "Password");
            }
            var remaining = Math.Max(1, MaxFailedAttempts - state.FailedLoginCount);
            throw new BusinessException(
                $"Tên đăng nhập hoặc mật khẩu không đúng. Còn {remaining} lần thử trước khi tài khoản bị tạm khóa.",
                "Password");
        }

        // Tự nâng cấp hash SHA-256 cũ (seed) sang PBKDF2 sau lần đăng nhập thành công đầu tiên
        var upgraded = PasswordHasher.IsLegacyHash(record.PasswordHash) ? PasswordHasher.Hash(password) : null;
        _users.RecordLoginSuccess(record.User.UserId, upgraded);
        return record.User;
    }

    /// <summary>Đổi mật khẩu của chính tài khoản đang đăng nhập (yêu cầu nhập đúng mật khẩu hiện tại).</summary>
    public void ChangePassword(int userId, string currentPassword, string newPassword, string confirmPassword)
    {
        if (userId <= 0)
            throw new BusinessException("Phiên đăng nhập không hợp lệ. Vui lòng đăng nhập lại.");
        if (string.IsNullOrWhiteSpace(currentPassword))
            throw new BusinessException("Vui lòng nhập mật khẩu hiện tại.", "CurrentPassword");
        if (string.IsNullOrWhiteSpace(newPassword))
            throw new BusinessException("Vui lòng nhập mật khẩu mới.", "NewPassword");
        if (newPassword.Length < 6)
            throw new BusinessException("Mật khẩu mới phải có ít nhất 6 ký tự.", "NewPassword");
        if (newPassword.Length > 64)
            throw new BusinessException("Mật khẩu mới tối đa 64 ký tự.", "NewPassword");
        if (newPassword.Any(char.IsWhiteSpace))
            throw new BusinessException("Mật khẩu mới không được chứa khoảng trắng.", "NewPassword");
        if (!newPassword.Any(char.IsLetter) || !newPassword.Any(char.IsDigit))
            throw new BusinessException("Mật khẩu mới phải gồm cả chữ và số.", "NewPassword");
        if (string.Equals(newPassword, currentPassword, StringComparison.Ordinal))
            throw new BusinessException("Mật khẩu mới phải khác mật khẩu hiện tại.", "NewPassword");
        if (!string.Equals(newPassword, confirmPassword, StringComparison.Ordinal))
            throw new BusinessException("Xác nhận mật khẩu không khớp với mật khẩu mới.", "ConfirmPassword");

        var record = _users.GetAuthById(userId);
        if (record is null || !record.User.IsActive)
            throw new BusinessException("Tài khoản không tồn tại hoặc đã bị vô hiệu hóa.");
        if (!PasswordHasher.Verify(currentPassword, record.PasswordHash))
            throw new BusinessException("Mật khẩu hiện tại không đúng.", "CurrentPassword");

        _users.ChangePassword(userId, PasswordHasher.Hash(newPassword));
    }
}
