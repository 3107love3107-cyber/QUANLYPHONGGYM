using GymPro.Domain.Exceptions;
using GymPro.Domain.Models;
using GymPro.WinForms.Controls;
using GymPro.WinForms.Theme;

namespace GymPro.WinForms.Forms;

/// <summary>Hộp thoại đổi mật khẩu của tài khoản đang đăng nhập.</summary>
public sealed class ChangePasswordForm : AppDialog
{
    private readonly AppServices _services;
    private readonly User _currentUser;

    private readonly InputBox _txtCurrent = new();
    private readonly InputBox _txtNew = new();
    private readonly InputBox _txtConfirm = new();
    private readonly AppCheckBox _chkShow = new();

    public ChangePasswordForm(AppServices services, User currentUser)
        : base("Đổi mật khẩu", $"Cập nhật mật khẩu đăng nhập cho tài khoản {currentUser.Username} ({currentUser.RoleText})", 520, 466, "Đổi mật khẩu")
    {
        _services = services;
        _currentUser = currentUser;
        BuildFields();
    }

    private void BuildFields()
    {
        const int width = 468;

        AddLabel("Mật khẩu hiện tại *", 0);
        _txtCurrent.Location = new Point(0, 21);
        _txtCurrent.Size = new Size(width, 40);
        _txtCurrent.MaxLength = 64;
        _txtCurrent.UseSystemPasswordChar = true;
        _txtCurrent.PlaceholderText = "Nhập mật khẩu đang sử dụng";
        _txtCurrent.TextChanged += (_, _) => _txtCurrent.SetError(false);
        ContentPanel.Controls.Add(_txtCurrent);

        AddLabel("Mật khẩu mới *", 78);
        _txtNew.Location = new Point(0, 99);
        _txtNew.Size = new Size(width, 40);
        _txtNew.MaxLength = 64;
        _txtNew.UseSystemPasswordChar = true;
        _txtNew.PlaceholderText = "Tối thiểu 6 ký tự, gồm chữ và số";
        _txtNew.TextChanged += (_, _) => _txtNew.SetError(false);
        ContentPanel.Controls.Add(_txtNew);

        AddLabel("Xác nhận mật khẩu mới *", 156);
        _txtConfirm.Location = new Point(0, 177);
        _txtConfirm.Size = new Size(width, 40);
        _txtConfirm.MaxLength = 64;
        _txtConfirm.UseSystemPasswordChar = true;
        _txtConfirm.PlaceholderText = "Nhập lại mật khẩu mới";
        _txtConfirm.TextChanged += (_, _) => _txtConfirm.SetError(false);
        ContentPanel.Controls.Add(_txtConfirm);

        _chkShow.Text = "Hiện mật khẩu";
        _chkShow.Location = new Point(0, 228);
        _chkShow.Size = new Size(width, 24);
        _chkShow.CheckedChanged += (_, _) =>
        {
            var show = _chkShow.Checked;
            _txtCurrent.UseSystemPasswordChar = !show;
            _txtNew.UseSystemPasswordChar = !show;
            _txtConfirm.UseSystemPasswordChar = !show;
        };
        ContentPanel.Controls.Add(_chkShow);

        var note = new Label
        {
            Text = "Mật khẩu mới phải có ít nhất 6 ký tự, gồm cả chữ và số, không chứa khoảng trắng và khác mật khẩu hiện tại. Sau khi đổi, hãy dùng mật khẩu mới ở lần đăng nhập kế tiếp.",
            Font = AppTheme.Body(8.4f),
            ForeColor = AppTheme.TextMuted,
            BackColor = AppTheme.Bg,
            AutoSize = false,
            Location = new Point(0, 262),
            Size = new Size(width, 48),
            UseCompatibleTextRendering = false
        };
        ContentPanel.Controls.Add(note);
    }

    private void AddLabel(string text, int y)
    {
        var lbl = new Label
        {
            Text = text,
            Font = AppTheme.Body(8.8f, FontStyle.Bold),
            ForeColor = AppTheme.TextSecondary,
            BackColor = AppTheme.Bg,
            AutoSize = true,
            Location = new Point(0, y),
            UseCompatibleTextRendering = false
        };
        ContentPanel.Controls.Add(lbl);
    }

    protected override bool ValidateAndSave()
    {
        ClearError();
        _txtCurrent.SetError(false);
        _txtNew.SetError(false);
        _txtConfirm.SetError(false);

        try
        {
            Cursor = Cursors.WaitCursor;
            _services.Auth.ChangePassword(_currentUser.UserId, _txtCurrent.Text, _txtNew.Text, _txtConfirm.Text);
            return true;
        }
        catch (BusinessException ex)
        {
            var focus = ex.Field switch
            {
                "NewPassword" => _txtNew,
                "ConfirmPassword" => _txtConfirm,
                _ => _txtCurrent
            };
            ShowError(ex.Message, focus);
            return false;
        }
        catch (Exception ex)
        {
            ShowError("Không thể đổi mật khẩu: " + ex.Message);
            return false;
        }
        finally
        {
            Cursor = Cursors.Default;
        }
    }
}
