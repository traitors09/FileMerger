using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace FileMerger.Views;

public enum MessageType
{
    Success,
    Error,
    Warning,
    Info
}

public partial class MessageWindow : Window
{
    public MessageWindow(string message, string title, MessageType type)
    {
        InitializeComponent();
        Owner = Application.Current.MainWindow;

        TitleText.Text = title;
        MessageText.Text = message;

        // 根据类型设置图标和颜色
        SetMessageTypeStyle(type);
    }

    private void SetMessageTypeStyle(MessageType type)
    {
        var (icon, color) = type switch
        {
            MessageType.Success => ("\uE73E", "#4ADE80"),      // ✓ 绿色
            MessageType.Error => ("\uE783", "#F87171"),        // ✗ 红色
            MessageType.Warning => ("\uE7BA", "#FBBF24"),      // ⚠ 黄色
            _ => ("\uE946", "#60A5FA")                         // ℹ 蓝色
        };

        IconText.Text = icon;
        IconText.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString(color));

        // 成功时给确定按钮加上成功色
        if (type == MessageType.Success)
        {
            OkButton.Style = FindResource("SuccessButton") as Style;
        }
    }

    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed)
        {
            try
            {
                DragMove();
            }
            catch
            {
                // 忽略 DragMove 异常
            }
        }
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e)
        => Close();

    private void OkButton_Click(object sender, RoutedEventArgs e)
        => Close();

    /// <summary>
    /// 静态显示方法，替代 MessageBox.Show
    /// </summary>
    public static void Show(string message, string title = "提示", MessageType type = MessageType.Info)
    {
        var window = new MessageWindow(message, title, type);
        window.ShowDialog();
    }

    public static void ShowSuccess(string message, string title = "成功")
        => Show(message, title, MessageType.Success);

    public static void ShowError(string message, string title = "错误")
        => Show(message, title, MessageType.Error);

    public static void ShowWarning(string message, string title = "警告")
        => Show(message, title, MessageType.Warning);
}
