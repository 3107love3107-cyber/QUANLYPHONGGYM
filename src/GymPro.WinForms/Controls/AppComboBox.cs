using System.Drawing.Drawing2D;
using GymPro.WinForms.Theme;

namespace GymPro.WinForms.Controls;

/// <summary>Bộ sưu tập mục cho AppComboBox (tương thích cách dùng Items.Add / AddRange / Count / indexer).</summary>
public sealed class ComboItemCollection
{
    private readonly List<object> _items = new();
    private readonly AppComboBox _owner;

    internal ComboItemCollection(AppComboBox owner) => _owner = owner;

    public int Count => _items.Count;
    public object this[int index] => _items[index];
    internal IReadOnlyList<object> Inner => _items;

    public void Add(object item)
    {
        _items.Add(item);
        _owner.NotifyItemsChanged();
    }

    public void AddRange(object[] items)
    {
        _items.AddRange(items);
        _owner.NotifyItemsChanged();
    }

    public void Clear()
    {
        _items.Clear();
        _owner.NotifyItemsChanged();
    }
}

/// <summary>ComboBox đồng bộ theme tối: ô bo góc + popup danh sách vẽ hoàn toàn bằng GDI+.</summary>
public class AppComboBox : UserControl
{
    private readonly ComboItemCollection _items;
    private int _selectedIndex = -1;
    private bool _hover;
    private bool _focused;
    private ComboPopup? _popup;

    public event EventHandler? SelectedIndexChanged;

    public AppComboBox()
    {
        _items = new ComboItemCollection(this);
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                 ControlStyles.SupportsTransparentBackColor | ControlStyles.Selectable, true);
        BackColor = AppTheme.InputBg;
        Font = AppTheme.Body(10f);
        Height = 36;
        TabStop = true;
        Cursor = Cursors.Hand;
    }

    public ComboItemCollection Items => _items;

    public int SelectedIndex
    {
        get => _selectedIndex;
        set
        {
            var index = value < -1 || value >= _items.Count ? -1 : value;
            if (_selectedIndex == index) return;
            _selectedIndex = index;
            Invalidate();
            SelectedIndexChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public object? SelectedItem => _selectedIndex >= 0 && _selectedIndex < _items.Count ? _items[_selectedIndex] : null;

    internal void NotifyItemsChanged()
    {
        if (_selectedIndex >= _items.Count) _selectedIndex = -1;
        Invalidate();
    }

    protected override void OnEnabledChanged(EventArgs e)
    {
        if (!Enabled && _popup is not null && !_popup.IsDisposed) _popup.Close();
        Invalidate();
        base.OnEnabledChanged(e);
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

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left && Enabled)
        {
            Focus();
            OpenPopup();
        }
        base.OnMouseDown(e);
    }

    protected override void OnGotFocus(EventArgs e)
    {
        _focused = true;
        Invalidate();
        base.OnGotFocus(e);
    }

    protected override void OnLostFocus(EventArgs e)
    {
        _focused = false;
        Invalidate();
        base.OnLostFocus(e);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (!Enabled)
        {
            base.OnKeyDown(e);
            return;
        }

        if (e.KeyCode is Keys.Enter or Keys.Space or Keys.Down or Keys.F4)
        {
            if (e.KeyCode == Keys.Down && _popup is null && _items.Count > 0)
                SelectedIndex = Math.Min(_items.Count - 1, _selectedIndex + 1);
            else
                OpenPopup();
            e.Handled = true;
            e.SuppressKeyPress = true;
            return;
        }
        if (e.KeyCode == Keys.Up && _popup is null && _items.Count > 0)
        {
            SelectedIndex = Math.Max(0, _selectedIndex <= 0 ? 0 : _selectedIndex - 1);
            e.Handled = true;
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
        var active = _popup is not null && !_popup.IsDisposed;
        var border = !Enabled ? AppTheme.Border : active || _focused ? AppTheme.Primary : _hover ? AppTheme.BorderLight : AppTheme.Border;
        var fill = Enabled ? AppTheme.InputBg : AppTheme.CardAlt;
        AppTheme.DrawRounded(g, rect, 10, fill, border, active || _focused ? 1.6f : 1f);

        var selected = SelectedItem;
        var text = selected?.ToString() ?? "Chọn...";
        var textColor = !Enabled ? AppTheme.TextDim : selected is null ? AppTheme.TextMuted : AppTheme.TextPrimary;
        var textRect = new Rectangle(12, 0, Math.Max(10, Width - 44), Height);
        TextRenderer.DrawText(g, text, Font, textRect, textColor,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);

        var arrowRect = new Rectangle(Width - 32, 0, 22, Height);
        TextRenderer.DrawText(g, "\uE70D", AppTheme.Icon(8.5f), arrowRect, active || _focused ? AppTheme.Primary : AppTheme.TextMuted,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
    }

    private void OpenPopup()
    {
        if (!Enabled || _items.Count == 0) return;
        if (_popup is not null && !_popup.IsDisposed)
        {
            _popup.Close();
            return;
        }

        var popup = new ComboPopup(_items.Inner, _selectedIndex);
        _popup = popup;
        popup.ItemChosen += index => SelectedIndex = index;
        popup.FormClosed += (_, _) =>
        {
            if (ReferenceEquals(_popup, popup)) _popup = null;
            Invalidate();
        };

        var area = Screen.FromControl(this).WorkingArea;
        var height = Math.Min(Math.Max(44, _items.Count * 34 + 10), 300);
        popup.Size = new Size(Math.Max(Width, 160), height);

        var below = PointToScreen(new Point(0, Height + 3));
        var x = Math.Max(area.Left + 4, Math.Min(below.X, area.Right - popup.Width - 4));
        var y = below.Y;
        if (y + popup.Height > area.Bottom)
            y = PointToScreen(Point.Empty).Y - popup.Height - 3;
        y = Math.Max(area.Top + 4, y);
        popup.Location = new Point(x, y);

        Invalidate();
        var owner = FindForm();
        if (owner is not null) popup.Show(owner);
        else popup.Show();
    }
}

/// <summary>Popup danh sách cho AppComboBox.</summary>
internal sealed class ComboPopup : Form
{
    private readonly ListBox _list = new();
    private bool _chosen;

    public event Action<int>? ItemChosen;

    public ComboPopup(IReadOnlyList<object> items, int selectedIndex)
    {
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        BackColor = AppTheme.Card;
        DoubleBuffered = true;
        Padding = new Padding(4);

        _list.Dock = DockStyle.Fill;
        _list.BorderStyle = BorderStyle.None;
        _list.BackColor = AppTheme.Card;
        _list.ForeColor = AppTheme.TextPrimary;
        _list.DrawMode = DrawMode.OwnerDrawFixed;
        _list.ItemHeight = 34;
        _list.IntegralHeight = false;
        _list.Font = AppTheme.Body(10f);
        _list.Cursor = Cursors.Hand;

        foreach (var item in items) _list.Items.Add(item);
        if (selectedIndex >= 0 && selectedIndex < _list.Items.Count) _list.SelectedIndex = selectedIndex;

        _list.DrawItem += List_DrawItem;
        _list.MouseMove += (_, e) =>
        {
            var index = _list.IndexFromPoint(e.Location);
            if (index >= 0 && index != _list.SelectedIndex) _list.SelectedIndex = index;
        };
        _list.MouseClick += (_, e) =>
        {
            if (e.Button != MouseButtons.Left) return;
            var index = _list.IndexFromPoint(e.Location);
            if (index >= 0) Choose(index);
        };
        _list.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                if (_list.SelectedIndex >= 0) Choose(_list.SelectedIndex);
            }
            else if (e.KeyCode == Keys.Escape)
            {
                Close();
            }
        };

        Controls.Add(_list);
        Deactivate += (_, _) => { if (!IsDisposed) Close(); };
        Shown += (_, _) =>
        {
            ApplyRegion();
            _list.Focus();
            if (_list.SelectedIndex >= 0) _list.TopIndex = Math.Max(0, _list.SelectedIndex - 1);
        };
        Resize += (_, _) => ApplyRegion();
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

    private void ApplyRegion()
    {
        if (Width <= 0 || Height <= 0) return;
        using var path = AppTheme.RoundedPath(new Rectangle(0, 0, Width, Height), 10);
        var old = Region;
        Region = new Region(path);
        old?.Dispose();
    }

    private void Choose(int index)
    {
        if (_chosen) return;
        _chosen = true;
        ItemChosen?.Invoke(index);
        Close();
    }

    private void List_DrawItem(object? sender, DrawItemEventArgs e)
    {
        if (e.Index < 0) return;
        var selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
        var bounds = new Rectangle(e.Bounds.X + 1, e.Bounds.Y + 1, e.Bounds.Width - 2, e.Bounds.Height - 2);
        using (var bg = new SolidBrush(AppTheme.Card)) e.Graphics.FillRectangle(bg, e.Bounds);
        if (selected) AppTheme.FillRounded(e.Graphics, bounds, 7, AppTheme.CardHover);

        var text = _list.GetItemText(_list.Items[e.Index]);
        TextRenderer.DrawText(e.Graphics, text, _list.Font,
            new Rectangle(e.Bounds.X + 10, e.Bounds.Y, e.Bounds.Width - 16, e.Bounds.Height),
            selected ? AppTheme.TextPrimary : AppTheme.TextSecondary,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using var pen = new Pen(AppTheme.BorderLight, 1f);
        using var path = AppTheme.RoundedPath(new Rectangle(0, 0, Width - 1, Height - 1), 10);
        e.Graphics.DrawPath(pen, path);
    }
}
