using System.Diagnostics.CodeAnalysis;
using System.Drawing.Drawing2D;
using GymPro.WinForms.Theme;

namespace GymPro.WinForms.Controls;

/// <summary>
/// Ô chọn ngày/giờ đồng bộ theme tối (thay cho DateTimePicker native vốn bị nền trắng trên Windows 10).
/// Hỗ trợ chế độ chỉ ngày hoặc ngày + giờ (ShowTime).
/// </summary>
public class DateInput : UserControl
{
    private DateTime _value = DateTime.Today;
    private DateTime _minDate = new(1900, 1, 1);
    private DateTime _maxDate = new(2100, 12, 31);
    private bool _focused;
    private CalendarPopup? _popup;

    public event EventHandler? ValueChanged;

    public bool ShowTime { get; set; }

    public DateInput()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                 ControlStyles.SupportsTransparentBackColor | ControlStyles.Selectable, true);
        BackColor = AppTheme.InputBg;
        Font = AppTheme.Body(10.2f);
        Height = 40;
        TabStop = true;
        Cursor = Cursors.Hand;
    }

    [AllowNull]
    public override string Text
    {
        get => ValueText;
        set { /* Giá trị hiển thị được quản lý qua thuộc tính Value */ }
    }

    public string ValueText => ShowTime ? _value.ToString("dd/MM/yyyy HH:mm") : _value.ToString("dd/MM/yyyy");

    public DateTime Value
    {
        get => _value;
        set
        {
            var clamped = Clamp(value);
            if (_value == clamped) return;
            _value = clamped;
            Invalidate();
            ValueChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public DateTime MinDate
    {
        get => _minDate;
        set
        {
            _minDate = value.Date;
            if (_value < _minDate) Value = _minDate;
            Invalidate();
        }
    }

    public DateTime MaxDate
    {
        get => _maxDate;
        set
        {
            _maxDate = value;
            if (_value > _maxDate) Value = _maxDate;
            Invalidate();
        }
    }

    private DateTime Clamp(DateTime value)
    {
        var date = value.Date;
        if (date < _minDate.Date) date = _minDate.Date;
        if (date > _maxDate.Date) date = _maxDate.Date;
        if (!ShowTime) return date;

        var result = new DateTime(date.Year, date.Month, date.Day, value.Hour, value.Minute, 0);
        if (result > _maxDate) result = _maxDate;
        if (result < _minDate) result = _minDate;
        return result;
    }

    protected override void OnEnabledChanged(EventArgs e)
    {
        Invalidate();
        base.OnEnabledChanged(e);
    }

    protected override void OnGotFocus(EventArgs e)
    {
        _focused = true;
        Invalidate();
        base.OnGotFocus(e);
    }

    protected override void OnLostFocus(EventArgs e)
    {
        if (_popup is null || _popup.IsDisposed) _focused = false;
        Invalidate();
        base.OnLostFocus(e);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left && Enabled)
        {
            Focus();
            OpenPopup();
        }
        base.OnMouseDown(e);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (Enabled && e.KeyCode is Keys.Enter or Keys.Space or Keys.Down)
        {
            e.Handled = true;
            e.SuppressKeyPress = true;
            OpenPopup();
            return;
        }
        base.OnKeyDown(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Parent?.BackColor ?? AppTheme.Card);

        var rect = new Rectangle(0, 0, Width - 1, Height - 1);
        var border = _focused ? AppTheme.Primary : AppTheme.Border;
        var fill = Enabled ? AppTheme.InputBg : AppTheme.CardAlt;
        AppTheme.DrawRounded(g, rect, 10, fill, border, _focused ? 1.6f : 1f);

        var textRect = new Rectangle(12, 0, Math.Max(10, Width - 50), Height);
        TextRenderer.DrawText(g, ValueText, Font, textRect, Enabled ? AppTheme.TextPrimary : AppTheme.TextDim,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);

        var iconRect = new Rectangle(Width - 36, 0, 26, Height);
        TextRenderer.DrawText(g, "\uE787", AppTheme.Icon(10.5f), iconRect, _focused ? AppTheme.Primary : AppTheme.TextMuted,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
    }

    private void OpenPopup()
    {
        if (!Enabled) return;
        if (_popup is not null && !_popup.IsDisposed)
        {
            _popup.Close();
            return;
        }

        var popup = new CalendarPopup(_value, _minDate, _maxDate, ShowTime);
        _popup = popup;
        popup.DateSelected += dt => Value = dt;
        popup.FormClosed += (_, _) =>
        {
            if (ReferenceEquals(_popup, popup)) _popup = null;
            _focused = false;
            Invalidate();
        };

        var area = Screen.FromControl(this).WorkingArea;
        var below = PointToScreen(new Point(0, Height + 4));
        var x = Math.Min(below.X, area.Right - popup.Width - 4);
        x = Math.Max(area.Left + 4, x);
        var y = below.Y;
        if (y + popup.Height > area.Bottom)
            y = PointToScreen(Point.Empty).Y - popup.Height - 4;
        y = Math.Max(area.Top + 4, y);
        popup.Location = new Point(x, y);

        _focused = true;
        Invalidate();
        var owner = FindForm();
        if (owner is not null) popup.Show(owner);
        else popup.Show();
    }
}

/// <summary>Popup lịch tháng nền tối, có thể kèm chọn giờ/phút.</summary>
internal sealed class CalendarPopup : Form
{
    private readonly DateTime _minDate;
    private readonly DateTime _maxDate;
    private readonly bool _showTime;
    private DateTime _month;
    private DateTime? _selectedDate;
    private int _hour;
    private int _minute;

    private readonly Label _lblMonth = new();
    private readonly CalendarDayButton[] _dayButtons = new CalendarDayButton[42];
    private readonly AppComboBox _cboHour = new();
    private readonly AppComboBox _cboMinute = new();

    public event Action<DateTime>? DateSelected;

    public CalendarPopup(DateTime initial, DateTime minDate, DateTime maxDate, bool showTime)
    {
        _minDate = minDate.Date;
        _maxDate = maxDate.Date;
        _showTime = showTime;
        _selectedDate = initial.Date;
        _hour = initial.Hour;
        _minute = initial.Minute;
        _month = new DateTime(initial.Year, initial.Month, 1);

        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        BackColor = AppTheme.Card;
        DoubleBuffered = true;
        KeyPreview = true;
        ClientSize = new Size(292, showTime ? 336 : 274);
        Font = AppTheme.Body(9f);

        BuildHeader();
        BuildWeekdays();
        BuildDays();
        if (showTime) BuildTimeFooter();

        Deactivate += (_, _) => { if (!IsDisposed) Close(); };
        Shown += (_, _) => ApplyRegion();
        Resize += (_, _) => ApplyRegion();
        RefreshMonth();
    }

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ClassStyle |= 0x20000;
            return cp;
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using var pen = new Pen(AppTheme.BorderLight, 1f);
        using var path = AppTheme.RoundedPath(new Rectangle(0, 0, Width - 1, Height - 1), 12);
        e.Graphics.DrawPath(pen, path);
    }

    private void ApplyRegion()
    {
        if (Width <= 0 || Height <= 0) return;
        using var path = AppTheme.RoundedPath(new Rectangle(0, 0, Width, Height), 12);
        var old = Region;
        Region = new Region(path);
        old?.Dispose();
    }

    private void BuildHeader()
    {
        var prev = new AppButton
        {
            Style = AppButtonStyle.Ghost,
            IconGlyph = "\uE76B",
            IconSize = 8.5f,
            Size = new Size(32, 32),
            CornerRadius = 8,
            Location = new Point(8, 8),
            TabStop = false
        };
        prev.Click += (_, _) => { _month = _month.AddMonths(-1); RefreshMonth(); };

        var next = new AppButton
        {
            Style = AppButtonStyle.Ghost,
            IconGlyph = "\uE76C",
            IconSize = 8.5f,
            Size = new Size(32, 32),
            CornerRadius = 8,
            Location = new Point(252, 8),
            TabStop = false
        };
        next.Click += (_, _) => { _month = _month.AddMonths(1); RefreshMonth(); };

        _lblMonth.AutoSize = false;
        _lblMonth.Size = new Size(200, 32);
        _lblMonth.Location = new Point(46, 8);
        _lblMonth.TextAlign = ContentAlignment.MiddleCenter;
        _lblMonth.Font = AppTheme.Display(11f);
        _lblMonth.ForeColor = AppTheme.TextPrimary;
        _lblMonth.BackColor = AppTheme.Card;
        _lblMonth.UseCompatibleTextRendering = false;

        Controls.Add(prev);
        Controls.Add(next);
        Controls.Add(_lblMonth);
    }

    private void BuildWeekdays()
    {
        var names = new[] { "T2", "T3", "T4", "T5", "T6", "T7", "CN" };
        for (var i = 0; i < 7; i++)
        {
            var lbl = new Label
            {
                Text = names[i],
                Font = AppTheme.Body(8f, FontStyle.Bold),
                ForeColor = AppTheme.TextMuted,
                BackColor = AppTheme.Card,
                AutoSize = false,
                Size = new Size(36, 20),
                Location = new Point(12 + i * 38, 46),
                TextAlign = ContentAlignment.MiddleCenter,
                UseCompatibleTextRendering = false
            };
            Controls.Add(lbl);
        }
    }

    private void BuildDays()
    {
        for (var i = 0; i < 42; i++)
        {
            var row = i / 7;
            var col = i % 7;
            var button = new CalendarDayButton
            {
                Location = new Point(12 + col * 38, 70 + row * 32),
                Size = new Size(36, 32)
            };
            button.DateClicked += OnDayClicked;
            _dayButtons[i] = button;
            Controls.Add(button);
        }
    }

    private void BuildTimeFooter()
    {
        for (var h = 0; h < 24; h++)
            _cboHour.Items.Add(new ComboItem<int>(h, h.ToString("00")));
        for (var m = 0; m < 60; m++)
            _cboMinute.Items.Add(new ComboItem<int>(m, m.ToString("00")));

        _cboHour.Location = new Point(42, 270);
        _cboHour.Size = new Size(62, 34);
        _cboHour.SelectedIndex = _hour;
        _cboHour.SelectedIndexChanged += (_, _) =>
        {
            if (_cboHour.SelectedItem is ComboItem<int> item) _hour = item.Value;
        };

        _cboMinute.Location = new Point(146, 270);
        _cboMinute.Size = new Size(62, 34);
        _cboMinute.SelectedIndex = _minute;
        _cboMinute.SelectedIndexChanged += (_, _) =>
        {
            if (_cboMinute.SelectedItem is ComboItem<int> item) _minute = item.Value;
        };

        var lblHour = MakeFooterLabel("Giờ", 14);
        var lblMinute = MakeFooterLabel("Phút", 112);

        var btnDone = new AppButton
        {
            Text = "Chọn",
            Style = AppButtonStyle.Primary,
            Font = AppTheme.Body(8.8f, FontStyle.Bold),
            Size = new Size(68, 34),
            CornerRadius = 9,
            Location = new Point(212, 271)
        };
        btnDone.Click += (_, _) => Complete();

        Controls.Add(lblHour);
        Controls.Add(_cboHour);
        Controls.Add(lblMinute);
        Controls.Add(_cboMinute);
        Controls.Add(btnDone);
    }

    private static Label MakeFooterLabel(string text, int x) => new()
    {
        Text = text,
        Font = AppTheme.Body(8.6f, FontStyle.Bold),
        ForeColor = AppTheme.TextSecondary,
        BackColor = AppTheme.Card,
        AutoSize = true,
        Location = new Point(x, 280),
        UseCompatibleTextRendering = false
    };

    private void RefreshMonth()
    {
        _lblMonth.Text = $"Tháng {_month.Month}, {_month.Year}";
        var first = new DateTime(_month.Year, _month.Month, 1);
        var offset = ((int)first.DayOfWeek + 6) % 7;
        var start = first.AddDays(-offset);

        for (var i = 0; i < 42; i++)
        {
            var date = start.AddDays(i);
            _dayButtons[i].SetState(
                date,
                date.Month == _month.Month && date.Year == _month.Year,
                _selectedDate.HasValue && date == _selectedDate.Value.Date,
                date.Date == DateTime.Today,
                date.Date >= _minDate && date.Date <= _maxDate);
        }
    }

    private void OnDayClicked(DateTime date)
    {
        _selectedDate = date.Date;
        RefreshMonth();
        if (!_showTime) Complete();
    }

    private void Complete()
    {
        if (!_selectedDate.HasValue) return;
        var date = _selectedDate.Value.Date;
        var result = _showTime ? date.AddHours(_hour).AddMinutes(_minute) : date;
        if (result > _maxDate) result = _maxDate;
        if (result < _minDate) result = _minDate;
        DateSelected?.Invoke(result);
        Close();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Escape)
        {
            Close();
            e.Handled = true;
            return;
        }
        if (e.KeyCode == Keys.Enter && _selectedDate.HasValue)
        {
            Complete();
            e.Handled = true;
            return;
        }
        base.OnKeyDown(e);
    }
}

internal sealed class CalendarDayButton : Button
{
    private DateTime _date;
    private bool _currentMonth;
    private bool _selected;
    private bool _today;
    private bool _available;
    private bool _hover;

    public event Action<DateTime>? DateClicked;

    public CalendarDayButton()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                 ControlStyles.SupportsTransparentBackColor, true);
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        BackColor = Color.Transparent;
        TabStop = false;
        Font = AppTheme.Body(9f);
    }

    public void SetState(DateTime date, bool currentMonth, bool selected, bool today, bool available)
    {
        _date = date;
        _currentMonth = currentMonth;
        _selected = selected;
        _today = today;
        _available = available;
        Text = date.Day.ToString();
        Enabled = currentMonth && available;
        Cursor = Enabled ? Cursors.Hand : Cursors.Default;
        Invalidate();
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        _hover = true;
        Invalidate();
        base.OnMouseEnter(e);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        _hover = false;
        Invalidate();
        base.OnMouseLeave(e);
    }

    protected override void OnClick(EventArgs e)
    {
        if (Enabled) DateClicked?.Invoke(_date);
        base.OnClick(e);
    }

    protected override void OnPaint(PaintEventArgs pevent)
    {
        var g = pevent.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(AppTheme.Card);

        var rect = new Rectangle(0, 0, Width - 1, Height - 1);
        if (_selected)
        {
            AppTheme.FillRounded(g, rect, 8, AppTheme.Primary);
        }
        else
        {
            if (_hover && Enabled) AppTheme.FillRounded(g, rect, 8, AppTheme.CardHover);
            if (_today && _currentMonth) AppTheme.DrawRounded(g, rect, 8, Color.Transparent, AppTheme.Primary, 1.2f);
        }

        var color = _selected ? AppTheme.OnPrimary
            : !_currentMonth || !_available ? AppTheme.TextDim
            : _today ? AppTheme.Primary : AppTheme.TextPrimary;

        TextRenderer.DrawText(g, _date.Day.ToString(), _selected ? AppTheme.Body(9f, FontStyle.Bold) : Font, rect, color,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
    }
}
