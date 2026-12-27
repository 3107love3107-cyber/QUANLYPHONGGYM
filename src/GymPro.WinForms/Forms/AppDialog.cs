using GymPro.WinForms.Controls;
using GymPro.WinForms.Theme;

namespace GymPro.WinForms.Forms;

/// <summary>Hộp thoại nhập liệu: header + nội dung + footer (Lỗi, Hủy, Lưu).</summary>
public abstract class AppDialog : AppWindow
{
    private readonly Panel _footerPanel;
    private readonly Label _errorLabel;
    protected AppButton SaveButton { get; }
    protected AppButton BtnCancel { get; }

    protected AppDialog(string title, string subtitle, int width, int height, string saveText = "Lưu", string cancelText = "Hủy")
        : base(title, subtitle, width, height)
    {
        _footerPanel = new Panel { Dock = DockStyle.Bottom, Height = 68, BackColor = AppTheme.Bg };

        _errorLabel = new Label
        {
            AutoSize = false,
            AutoEllipsis = true,
            BackColor = AppTheme.Bg,
            ForeColor = Color.FromArgb(252, 165, 165),
            Font = AppTheme.Body(9.2f),
            TextAlign = ContentAlignment.MiddleLeft,
            Visible = false
        };

        BtnCancel = new AppButton
        {
            Text = cancelText,
            Style = AppButtonStyle.Secondary,
            Width = 104,
            Height = 42
        };
        var saveFont = AppTheme.Body(10f, FontStyle.Bold);
        var saveTextWidth = TextRenderer.MeasureText(saveText, saveFont, new Size(1000, 100), TextFormatFlags.NoPadding).Width;
        SaveButton = new AppButton
        {
            Text = saveText,
            Style = AppButtonStyle.Primary,
            Width = Math.Max(138, saveTextWidth + 46),
            Height = 42
        };

        _footerPanel.Controls.Add(_errorLabel);
        _footerPanel.Controls.Add(BtnCancel);
        _footerPanel.Controls.Add(SaveButton);

        void LayoutFooter()
        {
            var w = _footerPanel.ClientSize.Width - 26;
            var h = _footerPanel.ClientSize.Height;
            SaveButton.Location = new Point(Math.Max(0, w - SaveButton.Width), (h - SaveButton.Height) / 2 + 2);
            BtnCancel.Location = new Point(Math.Max(0, SaveButton.Left - BtnCancel.Width - 10), SaveButton.Top);
            _errorLabel.Location = new Point(26, (h - 40) / 2 + 2);
            _errorLabel.Size = new Size(Math.Max(10, BtnCancel.Left - 26 - 14), 40);
        }

        _footerPanel.Resize += (_, _) => LayoutFooter();
        LayoutFooter();

        BtnCancel.Click += (_, _) =>
        {
            DialogResult = DialogResult.Cancel;
            Close();
        };
        SaveButton.Click += (_, _) =>
        {
            if (ValidateAndSave())
            {
                DialogResult = DialogResult.OK;
                Close();
            }
        };

        Controls.Add(_footerPanel);

        // Đưa focus vào ô nhập đầu tiên khi hộp thoại mở (nguyên tắc modal focus: bàn phím dùng được ngay)
        Shown += (_, _) => FocusFirstInput();
    }

    private void FocusFirstInput()
    {
        var target = FindFirstInput(ContentPanel, inputsOnly: true)
                     ?? FindFirstInput(ContentPanel, inputsOnly: false)
                     ?? (Control?)SaveButton;
        if (target is InputBox input) input.FocusInput();
        else target?.Focus();
    }

    private static Control? FindFirstInput(Control parent, bool inputsOnly)
    {
        foreach (Control c in parent.Controls)
        {
            if (c is InputBox or AppComboBox or DateInput)
            {
                if (c.Visible && c.Enabled && c.TabStop) return c;
            }
            else if (!inputsOnly && c is AppCheckBox)
            {
                if (c.Visible && c.Enabled && c.TabStop) return c;
            }

            var nested = FindFirstInput(c, inputsOnly);
            if (nested is not null) return nested;
        }
        return null;
    }

    /// <summary>Kiểm tra và lưu dữ liệu. Trả về true để đóng hộp thoại với DialogResult.OK.</summary>
    protected abstract bool ValidateAndSave();

    protected void ShowError(string message, Control? focus = null)
    {
        _errorLabel.ForeColor = Color.FromArgb(252, 165, 165);
        _errorLabel.Text = message;
        _errorLabel.Visible = true;

        switch (focus)
        {
            case InputBox input:
                input.SetError(true);
                input.FocusInput();
                break;
            case not null:
                focus.Focus();
                break;
        }
    }

    protected void ShowNotice(string message)
    {
        _errorLabel.ForeColor = Color.FromArgb(74, 222, 128);
        _errorLabel.Text = message;
        _errorLabel.Visible = true;
    }

    protected void ClearError()
    {
        _errorLabel.Visible = false;
        _errorLabel.Text = string.Empty;
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Enter && !e.Shift && !e.Control)
        {
            if (ActiveControl is DateInput)
            {
                base.OnKeyDown(e);
                return;
            }
            var activeIsMultiline = ActiveControl is TextBox { Multiline: true } or InputBox { Multiline: true };
            if (!activeIsMultiline && SaveButton.Enabled)
            {
                SaveButton.PerformClick();
                e.SuppressKeyPress = true;
                e.Handled = true;
                return;
            }
        }
        base.OnKeyDown(e);
    }
}
