using System.Drawing.Drawing2D;
using GymPro.WinForms.Theme;

namespace GymPro.WinForms.Controls;

/// <summary>Ô nhập liệu bo góc, có placeholder, trạng thái focus / lỗi và chế độ mật khẩu.</summary>
public class InputBox : UserControl
{
    private readonly TextBox _inner = new();
    private bool _focused;
    private bool _hasError;
    private bool _multiline;

    public new event EventHandler? TextChanged;
    public new event KeyEventHandler? KeyDown;

    public InputBox()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                 ControlStyles.SupportsTransparentBackColor, true);

        BackColor = AppTheme.InputBg;
        Font = AppTheme.Body(10.5f);
        Height = 42;
        Cursor = Cursors.IBeam;

        _inner.BorderStyle = BorderStyle.None;
        _inner.BackColor = AppTheme.InputBg;
        _inner.ForeColor = AppTheme.TextPrimary;
        _inner.Font = Font;
        _inner.AutoSize = false;
        _inner.TextChanged += (_, e) => TextChanged?.Invoke(this, e);
        _inner.KeyDown += (_, e) => KeyDown?.Invoke(this, e);
        _inner.Enter += (_, _) => { _focused = true; Invalidate(); };
        _inner.Leave += (_, _) => { _focused = false; Invalidate(); };
        _inner.MouseEnter += (_, _) => Cursor = Cursors.IBeam;

        Controls.Add(_inner);
    }

    public TextBox InnerTextBox => _inner;

    [System.Diagnostics.CodeAnalysis.AllowNull]
    public override string Text
    {
        get => _inner.Text;
        set => _inner.Text = value ?? string.Empty;
    }

    public string PlaceholderText
    {
        get => _inner.PlaceholderText;
        set => _inner.PlaceholderText = value;
    }

    public bool UseSystemPasswordChar
    {
        get => _inner.UseSystemPasswordChar;
        set => _inner.UseSystemPasswordChar = value;
    }

    public bool ReadOnly
    {
        get => _inner.ReadOnly;
        set
        {
            _inner.ReadOnly = value;
            _inner.BackColor = value ? AppTheme.CardAlt : AppTheme.InputBg;
            Invalidate();
        }
    }

    public int MaxLength
    {
        get => _inner.MaxLength;
        set => _inner.MaxLength = value;
    }

    public CharacterCasing CharacterCasing
    {
        get => _inner.CharacterCasing;
        set => _inner.CharacterCasing = value;
    }

    public bool Multiline
    {
        get => _multiline;
        set
        {
            _multiline = value;
            _inner.Multiline = value;
            _inner.ScrollBars = ScrollBars.None;
            _inner.AcceptsReturn = value;
            LayoutInner();
            Invalidate();
        }
    }

    public void SetError(bool hasError)
    {
        if (_hasError == hasError) return;
        _hasError = hasError;
        Invalidate();
    }

    public void FocusInput()
    {
        _inner.Focus();
        _inner.SelectionStart = _inner.TextLength;
    }

    public void SelectAll() => _inner.SelectAll();

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        LayoutInner();
    }

    protected override void OnFontChanged(EventArgs e)
    {
        base.OnFontChanged(e);
        if (_inner is not null) _inner.Font = Font;
        LayoutInner();
    }

    private void LayoutInner()
    {
        if (_inner is null) return;
        if (_multiline)
        {
            _inner.Bounds = new Rectangle(12, 9, Math.Max(10, Width - 24), Math.Max(10, Height - 18));
        }
        else
        {
            _inner.Height = 24;
            _inner.Location = new Point(12, Math.Max(2, (Height - _inner.Height) / 2));
            _inner.Width = Math.Max(10, Width - 24);
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Parent?.BackColor ?? AppTheme.Card);

        var rect = new Rectangle(0, 0, Width - 1, Height - 1);
        var border = _hasError ? AppTheme.Danger : _focused ? AppTheme.Primary : AppTheme.Border;
        var fill = ReadOnly ? AppTheme.CardAlt : AppTheme.InputBg;
        AppTheme.DrawRounded(g, rect, 10, fill, border, _focused || _hasError ? 1.6f : 1f);
    }
}
