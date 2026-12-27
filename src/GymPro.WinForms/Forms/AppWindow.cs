using GymPro.WinForms.Controls;
using GymPro.WinForms.Helpers;
using GymPro.WinForms.Theme;

namespace GymPro.WinForms.Forms;

/// <summary>Cửa sổ nền tối không viền, có thanh tiêu đề kéo thả và bo góc.</summary>
public class AppWindow : Form
{
    protected Panel HeaderPanel { get; }
    protected Panel ContentPanel { get; }
    protected Label TitleLabel { get; }
    protected Label SubtitleLabel { get; }
    protected AppButton CloseButton { get; }
    protected int CornerRadius { get; set; } = 16;

    public AppWindow(string title, string subtitle, int width, int height)
    {
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.CenterParent;
        BackColor = AppTheme.Bg;
        ForeColor = AppTheme.TextPrimary;
        Font = AppTheme.Body(10f);
        ClientSize = new Size(width, height);
        AutoScaleMode = AutoScaleMode.Dpi;
        KeyPreview = true;
        ShowInTaskbar = false;
        DoubleBuffered = true;
        Icon = BrandLogo.AppIcon;

        HeaderPanel = new Panel { Dock = DockStyle.Top, Height = 70, BackColor = AppTheme.Bg };
        TitleLabel = new Label
        {
            Text = title,
            Font = AppTheme.Display(16f),
            ForeColor = AppTheme.TextPrimary,
            BackColor = AppTheme.Bg,
            AutoSize = true,
            Location = new Point(26, 15),
            UseMnemonic = false,
            UseCompatibleTextRendering = false
        };
        SubtitleLabel = new Label
        {
            Text = subtitle,
            Font = AppTheme.Body(9f),
            ForeColor = AppTheme.TextMuted,
            BackColor = AppTheme.Bg,
            AutoSize = true,
            Location = new Point(26, 43),
            UseMnemonic = false,
            UseCompatibleTextRendering = false
        };

        CloseButton = new AppButton
        {
            Style = AppButtonStyle.Ghost,
            IconGlyph = "\uE711",
            IconSize = 9f,
            Width = 36,
            Height = 36,
            CornerRadius = 9,
            TabStop = true
        };
        CloseButton.Click += (_, _) => CloseWindow();

        HeaderPanel.Controls.Add(TitleLabel);
        HeaderPanel.Controls.Add(SubtitleLabel);
        HeaderPanel.Controls.Add(CloseButton);

        ContentPanel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = AppTheme.Bg,
            Padding = new Padding(26, 0, 26, 18)
        };

        Controls.Add(ContentPanel);
        Controls.Add(HeaderPanel);

        NativeMethods.EnableDrag(HeaderPanel, this);
        NativeMethods.EnableDrag(TitleLabel, this);
        NativeMethods.EnableDrag(SubtitleLabel, this);

        Resize += (_, _) =>
        {
            ApplyRegion();
            CloseButton.Location = new Point(ClientSize.Width - 52, 15);
        };
        Shown += (_, _) => ApplyRegion();

        var tip = new ToolTip();
        tip.SetToolTip(CloseButton, "Đóng (Esc)");
    }

    protected virtual void CloseWindow()
    {
        if (Modal) DialogResult = DialogResult.Cancel;
        Close();
    }

    protected void ApplyRegion()
    {
        if (WindowState == FormWindowState.Maximized)
        {
            Region = null;
            return;
        }
        if (Width <= 0 || Height <= 0) return;
        using var path = AppTheme.RoundedPath(new Rectangle(0, 0, Width, Height), CornerRadius);
        var old = Region;
        Region = new Region(path);
        old?.Dispose();
    }

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ClassStyle |= 0x20000; // CS_DROPSHADOW
            return cp;
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Escape)
        {
            CloseWindow();
            e.Handled = true;
            return;
        }
        base.OnKeyDown(e);
    }
}
