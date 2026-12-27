namespace GymPro.WinForms.Controls;

/// <summary>Mục trong ComboBox: hiển thị Text nhưng lấy Value khi xử lý.</summary>
public sealed class ComboItem<T>
{
    public T Value { get; }
    public string Text { get; }

    public ComboItem(T value, string text)
    {
        Value = value;
        Text = text;
    }

    public override string ToString() => Text;
}
