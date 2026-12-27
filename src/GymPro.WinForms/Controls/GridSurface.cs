using GymPro.WinForms.Theme;

namespace GymPro.WinForms.Controls;

/// <summary>DataGridView bật double buffer để cuộn mượt, không bị nhấp nháy.</summary>
public class AppGrid : DataGridView
{
    public AppGrid()
    {
        DoubleBuffered = true;
        SetStyle(ControlStyles.OptimizedDoubleBuffer, true);
    }
}

/// <summary>Vùng lưới dữ liệu có lớp phủ thông báo khi danh sách rỗng.</summary>
public class GridSurface : Panel
{
    private readonly Label _emptyLabel;

    public AppGrid Grid { get; }

    public GridSurface()
    {
        BackColor = AppTheme.Card;
        Margin = new Padding(0);
        Padding = new Padding(0);

        Grid = new AppGrid { Dock = DockStyle.Fill, BackgroundColor = AppTheme.Card };
        _emptyLabel = new Label
        {
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleCenter,
            ForeColor = AppTheme.TextMuted,
            Font = AppTheme.Body(10f),
            BackColor = AppTheme.Card,
            Visible = false,
            Padding = new Padding(24)
        };

        Controls.Add(Grid);
        Controls.Add(_emptyLabel);
    }

    public void Bind<T>(IEnumerable<T> items, string emptyText)
    {
        var list = items as IList<T> ?? items.ToList();
        Grid.DataSource = null;
        Grid.DataSource = list;
        Grid.ClearSelection();

        if (list.Count == 0)
        {
            _emptyLabel.Text = emptyText;
            _emptyLabel.Visible = true;
            _emptyLabel.BringToFront();
        }
        else
        {
            _emptyLabel.Visible = false;
        }
    }

    public T? SelectedItem<T>() where T : class => Grid.CurrentRow?.DataBoundItem as T;
}
