using System.Drawing.Drawing2D;
using GymPro.WinForms.Theme;

namespace GymPro.WinForms.Helpers;

/// <summary>Thông báo nổi (toast) ở đáy cửa sổ, tự đóng sau 2,4 giây.</summary>
public static class Toast
{
    public static void Show(IWin32Window? owner, string message, bool success = true)
    {
        var ownerForm = owner as Form ?? Form.ActiveForm;
        var form = new Form
        {
            FormBorderStyle = FormBorderStyle.None,
            ShowInTaskbar = false,
            StartPosition = FormStartPosition.Manual,
            BackColor = success ? Color.FromArgb(20, 56, 40) : Color.FromArgb(66, 27, 32),
            Size = new Size(440, 50)
        };

        var icon = new Label
        {
            Text = success ? "\uE73E" : "\uE783",
            Font = AppTheme.Icon(12f),
            ForeColor = success ? Color.FromArgb(74, 222, 128) : Color.FromArgb(252, 165, 165),
            BackColor = form.BackColor,
            AutoSize = false,
            Size = new Size(34, 50),
            Location = new Point(10, 0),
            TextAlign = ContentAlignment.MiddleCenter
        };
        var label = new Label
        {
            Text = message,
            Font = AppTheme.Body(9.6f, FontStyle.Bold),
            ForeColor = AppTheme.TextPrimary,
            BackColor = form.BackColor,
            AutoSize = false,
            Location = new Point(46, 0),
            Size = new Size(380, 50),
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true,
            UseMnemonic = false,
            UseCompatibleTextRendering = false
        };
        form.Controls.Add(icon);
        form.Controls.Add(label);

        form.Resize += (_, _) =>
        {
            using var path = AppTheme.RoundedPath(new Rectangle(0, 0, form.Width, form.Height), 14);
            form.Region = new Region(path);
        };
        form.Paint += (_, e) =>
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using var pen = new Pen(success ? Color.FromArgb(46, 110, 78) : Color.FromArgb(120, 52, 60), 1.2f);
            using var path = AppTheme.RoundedPath(new Rectangle(0, 0, form.Width - 1, form.Height - 1), 14);
            e.Graphics.DrawPath(pen, path);
        };

        if (ownerForm is not null)
        {
            form.Location = new Point(
                ownerForm.Left + Math.Max(0, (ownerForm.Width - form.Width) / 2),
                ownerForm.Top + Math.Max(0, ownerForm.Height - form.Height - 42));
        }
        else
        {
            var area = Screen.PrimaryScreen?.WorkingArea ?? new Rectangle(0, 0, 1280, 720);
            form.Location = new Point(area.Left + (area.Width - form.Width) / 2, area.Bottom - form.Height - 40);
        }

        var timer = new System.Windows.Forms.Timer { Interval = 2400 };
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            timer.Dispose();
            form.Close();
        };
        form.Shown += (_, _) => timer.Start();
        form.FormClosed += (_, _) => form.Dispose();
        if (ownerForm is not null) form.Show(ownerForm);
        else form.Show();
    }
}
