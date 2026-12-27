using GymPro.WinForms.Controls;
using GymPro.WinForms.Helpers;
using GymPro.WinForms.Theme;

namespace GymPro.WinForms.Forms;

/// <summary>Hộp thoại xác nhận nền tối dùng cho thao tác khóa / hủy / đăng xuất.</summary>
public sealed class ConfirmDialog : AppWindow
{
    public ConfirmDialog(string title, string message, string confirmText, bool danger, string iconGlyph)
        : base(title, "Vui lòng xác nhận trước khi tiếp tục", 480, 276)
    {
        var icon = new Label
        {
            Text = iconGlyph,
            Font = AppTheme.Icon(17f),
            ForeColor = danger ? AppTheme.Danger : AppTheme.Warning,
            BackColor = danger ? Color.FromArgb(58, 26, 31) : Color.FromArgb(58, 44, 20),
            Size = new Size(46, 46),
            Location = new Point(0, 8),
            TextAlign = ContentAlignment.MiddleCenter
        };
        Ui.ApplyRoundedRegion(icon, 12);

        var lblMessage = new Label
        {
            Text = message,
            Font = AppTheme.Body(10.2f),
            ForeColor = AppTheme.TextSecondary,
            BackColor = AppTheme.Bg,
            AutoSize = false,
            Location = new Point(62, 4),
            Size = new Size(366, 88),
            UseMnemonic = false,
            UseCompatibleTextRendering = false
        };

        var btnCancel = new AppButton
        {
            Text = "Hủy",
            Style = AppButtonStyle.Secondary,
            Width = 104,
            Height = 42,
            Anchor = AnchorStyles.Bottom | AnchorStyles.Right,
            Location = new Point(168, 152)
        };
        var btnConfirm = new AppButton
        {
            Text = confirmText,
            Style = danger ? AppButtonStyle.Danger : AppButtonStyle.Primary,
            Width = 146,
            Height = 42,
            Anchor = AnchorStyles.Bottom | AnchorStyles.Right,
            Location = new Point(282, 152)
        };

        btnCancel.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };
        btnConfirm.Click += (_, _) => { DialogResult = DialogResult.OK; Close(); };

        ContentPanel.Controls.Add(icon);
        ContentPanel.Controls.Add(lblMessage);
        ContentPanel.Controls.Add(btnCancel);
        ContentPanel.Controls.Add(btnConfirm);
    }

    public static bool Show(IWin32Window owner, string title, string message, string confirmText = "Xác nhận",
        bool danger = false, string iconGlyph = "\uE7BA")
    {
        using var dialog = new ConfirmDialog(title, message, confirmText, danger, iconGlyph);
        return dialog.ShowDialog(owner) == DialogResult.OK;
    }
}
