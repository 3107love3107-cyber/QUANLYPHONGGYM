namespace GymPro.Domain.Exceptions;

/// <summary>
/// Lỗi nghiệp vụ có thể hiển thị trực tiếp cho người dùng.
/// Field (nếu có) cho biết trường dữ liệu gây lỗi để form hiển thị đúng chỗ.
/// </summary>
public class BusinessException : Exception
{
    public string? Field { get; }

    public BusinessException(string message, string? field = null) : base(message)
    {
        Field = field;
    }
}
