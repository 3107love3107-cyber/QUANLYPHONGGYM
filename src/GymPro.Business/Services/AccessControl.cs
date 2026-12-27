using GymPro.Domain.Abstractions;
using GymPro.Domain.Exceptions;
using GymPro.Domain.Models;

namespace GymPro.Business.Services;

/// <summary>
/// Kiểm tra quyền của tài khoản đang thao tác (actor) dựa trên vai trò lưu trong CSDL.
/// Mọi thao tác nhạy cảm ở tầng nghiệp vụ đều đi qua đây, kể cả khi UI đã ẩn nút.
/// </summary>
public sealed class AccessControl
{
    private readonly IUserRepository _users;

    public AccessControl(IUserRepository users) => _users = users;

    /// <summary>Trả về tài khoản nếu có quyền, ngược lại ném BusinessException.</summary>
    public User Demand(int? actorId, string permission)
    {
        if (actorId is null or <= 0)
            throw new BusinessException("Phiên đăng nhập không hợp lệ. Vui lòng đăng nhập lại.");

        var user = _users.GetById(actorId.Value)
            ?? throw new BusinessException("Không tìm thấy tài khoản đang thao tác. Vui lòng đăng nhập lại.");
        if (!user.IsActive)
            throw new BusinessException("Tài khoản đã bị vô hiệu hóa, không thể thực hiện thao tác.");
        if (!user.Can(permission))
            throw new BusinessException($"Tài khoản \"{user.Username}\" ({user.RoleText}) không có quyền thực hiện chức năng này.");

        return user;
    }
}
