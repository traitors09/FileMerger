using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using FileMerger.Models;
using FileMerger.ViewModels;

namespace FileMerger;

public partial class MainWindow : Window
{
    private MainViewModel ViewModel => (MainViewModel)DataContext;

    // ---- 拖拽排序相关 ----
    private Point _dragStartPoint;
    private ListBoxItem? _draggedItemContainer;
    private int _draggedIndex = -1;

    public MainWindow()
    {
        InitializeComponent();
        Loaded += (_, _) => ViewModel.SetOwner(this);
    }

    // ========================
    //  自定义标题栏
    // ========================

    private void Window_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        // 如果点击的是按钮或按钮内部元素，不拦截，让按钮 Click 正常触发
        if (IsButtonClick(e.OriginalSource))
        {
            return;
        }

        // 双击切换最大化
        if (e.ClickCount == 2)
        {
            ToggleMaximize();
            e.Handled = true;
            return;
        }

        // 拖拽窗口（AllowsTransparency=true 时 DragMove 可能抛异常）
        try
        {
            DragMove();
        }
        catch (InvalidOperationException)
        {
            // 鼠标状态异常时 DragMove 会失败，忽略即可
        }
        catch (Exception ex)
        {
            LogError("DragMove", ex);
        }
    }

    /// <summary>
    /// 判断点击源是否来自按钮或按钮内部元素
    /// </summary>
    private static bool IsButtonClick(object source)
    {
        if (source is Button)
            return true;

        if (source is DependencyObject dep)
        {
            var parent = VisualTreeHelper.GetParent(dep);
            while (parent != null)
            {
                if (parent is Button)
                    return true;
                parent = VisualTreeHelper.GetParent(parent);
            }
        }
        return false;
    }

    private void ToggleMaximize()
    {
        try
        {
            if (WindowState == WindowState.Maximized)
            {
                WindowState = WindowState.Normal;
                WindowRoot.CornerRadius = new CornerRadius(16);
            }
            else
            {
                WindowRoot.CornerRadius = new CornerRadius(0);
                WindowState = WindowState.Maximized;
            }
        }
        catch (Exception ex)
        {
            LogError("ToggleMaximize", ex);
        }
    }

    private void BtnMinimize_Click(object sender, RoutedEventArgs e)
        => WindowState = WindowState.Minimized;

    private void BtnClose_Click(object sender, RoutedEventArgs e)
        => Application.Current.Shutdown();

    // ========================
    //  外部文件拖放
    // ========================

    private void DropZone_DragEnter(object sender, DragEventArgs e)
    {
        try
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                ViewModel.IsDraggingOver = true;
                e.Effects = DragDropEffects.Copy;
            }
            else
            {
                e.Effects = DragDropEffects.None;
            }
        }
        catch (Exception ex)
        {
            LogError("DropZone_DragEnter", ex);
            e.Effects = DragDropEffects.None;
        }
        e.Handled = true;
    }

    private void DropZone_DragLeave(object sender, DragEventArgs e)
    {
        try
        {
            ViewModel.IsDraggingOver = false;
        }
        catch (Exception ex)
        {
            LogError("DropZone_DragLeave", ex);
        }
        e.Handled = true;
    }

    private void DropZone_Drop(object sender, DragEventArgs e)
    {
        e.Handled = true;
        try
        {
            ViewModel.IsDraggingOver = false;

            if (!e.Data.GetDataPresent(DataFormats.FileDrop))
                return;

            var raw = e.Data.GetData(DataFormats.FileDrop);
            if (raw is not string[] filePaths || filePaths.Length == 0)
                return;

            ViewModel.HandleFilesDrop(filePaths);
        }
        catch (Exception ex)
        {
            LogError("DropZone_Drop", ex);
        }
    }

    // ========================
    //  列表内拖拽排序
    // ========================

    private void FileList_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        try
        {
            _dragStartPoint = e.GetPosition(null);
            _draggedItemContainer = FindVisualParent<ListBoxItem>((DependencyObject)e.OriginalSource);
            if (_draggedItemContainer != null)
            {
                _draggedIndex = FileListBox.ItemContainerGenerator.IndexFromContainer(_draggedItemContainer);
            }
        }
        catch (Exception ex)
        {
            LogError("FileList_PreviewMouseLeftButtonDown", ex);
            _draggedItemContainer = null;
            _draggedIndex = -1;
        }
    }

    private void FileList_PreviewMouseMove(object sender, MouseEventArgs e)
    {
        try
        {
            if (e.LeftButton != MouseButtonState.Pressed || _draggedItemContainer == null)
                return;

            var currentPos = e.GetPosition(null);
            var diff = _dragStartPoint - currentPos;

            if (Math.Abs(diff.X) > SystemParameters.MinimumHorizontalDragDistance ||
                Math.Abs(diff.Y) > SystemParameters.MinimumVerticalDragDistance)
            {
                var data = new DataObject("FileMergerItem", _draggedIndex);
                DragDrop.DoDragDrop(_draggedItemContainer, data, DragDropEffects.Move);
                _draggedItemContainer = null;
                _draggedIndex = -1;
            }
        }
        catch (Exception ex)
        {
            LogError("FileList_PreviewMouseMove", ex);
            _draggedItemContainer = null;
            _draggedIndex = -1;
        }
    }

    private void FileList_Drop(object sender, DragEventArgs e)
    {
        e.Handled = true;
        try
        {
            // 只处理内部排序拖拽，文件拖放交给 DropZone
            if (!e.Data.GetDataPresent("FileMergerItem"))
                return;

            var raw = e.Data.GetData("FileMergerItem");
            if (raw is not int fromIndex)
                return;

            var target = FindVisualParent<ListBoxItem>((DependencyObject)e.OriginalSource);
            if (target == null)
                return;

            var toIndex = FileListBox.ItemContainerGenerator.IndexFromContainer(target);
            if (toIndex < 0)
                return;

            ViewModel.MoveItem(fromIndex, toIndex);
        }
        catch (Exception ex)
        {
            LogError("FileList_Drop", ex);
        }
    }

    // ========================
    //  辅助方法
    // ========================

    private static T? FindVisualParent<T>(DependencyObject child) where T : DependencyObject
    {
        var parent = VisualTreeHelper.GetParent(child);
        while (parent != null)
        {
            if (parent is T typed)
                return typed;
            parent = VisualTreeHelper.GetParent(parent);
        }
        return null;
    }

    /// <summary>
    /// 写入错误日志（App 全局日志的同级目录）
    /// </summary>
    private static void LogError(string location, Exception ex)
    {
        try
        {
            var dir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "FileMerger");
            Directory.CreateDirectory(dir);
            File.AppendAllText(Path.Combine(dir, "error.log"),
                $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [{location}]\n" +
                $"{ex.GetType().Name}: {ex.Message}\n" +
                $"{ex.StackTrace}\n\n");
        }
        catch
        {
            // 日志写入失败忽略
        }
    }
}
