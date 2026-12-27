using GymPro.Domain.Models;
using GymPro.WinForms.Theme;

namespace GymPro.WinForms.Pages;

/// <summary>Giao diện trang nghiệp vụ được MainForm gọi RefreshData mỗi khi điều hướng tới.</summary>
public interface IPage
{
    void RefreshData();
}
