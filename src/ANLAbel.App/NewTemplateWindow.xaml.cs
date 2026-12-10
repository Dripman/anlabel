using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using ANLAbel.App.ViewModels;

namespace ANLAbel.App;

public partial class NewTemplateWindow : Window
{
    public NewTemplateRequest? Request { get; private set; }

    public NewTemplateWindow()
    {
        InitializeComponent();
    }

    private void Create_Click(object sender, RoutedEventArgs e)
    {
        if (!TryReadPositiveDouble(WidthBox.Text, out var width) ||
            !TryReadPositiveDouble(HeightBox.Text, out var height) ||
            DpiBox.SelectedItem is not ComboBoxItem dpiItem ||
            !int.TryParse(dpiItem.Content?.ToString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var dpi))
        {
            MessageBox.Show(this, "请输入有效的宽度、高度和 DPI。", "模板参数无效", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        Request = new NewTemplateRequest(string.IsNullOrWhiteSpace(NameBox.Text) ? "未命名标签" : NameBox.Text.Trim(), width, height, dpi);
        DialogResult = true;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }

    private static bool TryReadPositiveDouble(string text, out double value)
    {
        return double.TryParse(text, NumberStyles.Float, CultureInfo.CurrentCulture, out value) && value > 0;
    }
}
