using System.IO;
using System.Windows;
using System.Windows.Threading;

namespace FileMerger;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // ---- UI 线程未处理异常 ----
        DispatcherUnhandledException += (_, args) =>
        {
            Log(args.Exception);
            MessageBox.Show(
                $"程序发生未处理异常:\n\n{args.Exception.Message}\n\n" +
                $"详细信息已写入:\n{GetLogPath()}",
                "文件合并工具 - 异常",
                MessageBoxButton.OK, MessageBoxImage.Error);
            args.Handled = true; // 阻止崩溃，尝试继续运行
        };

        // ---- 后台线程未处理异常（致命） ----
        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
        {
            var ex = args.ExceptionObject as Exception;
            Log(ex);
            if (args.IsTerminating)
            {
                MessageBox.Show(
                    $"程序遇到致命错误即将关闭:\n\n{ex?.Message}\n\n" +
                    $"详细信息已写入:\n{GetLogPath()}",
                    "文件合并工具 - 致命错误",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        };

        // ---- Task 内未观察到的异常 ----
        TaskScheduler.UnobservedTaskException += (_, args) =>
        {
            Log(args.Exception);
            args.SetObserved();
        };
    }

    private static string GetLogPath()
    {
        var dir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "FileMerger");
        Directory.CreateDirectory(dir);
        return Path.Combine(dir, "error.log");
    }

    private static void Log(Exception? ex)
    {
        if (ex == null) return;
        try
        {
            var logPath = GetLogPath();
            File.AppendAllText(logPath,
                $"================================================================\n" +
                $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}]\n" +
                $"Type:    {ex.GetType().FullName}\n" +
                $"Message: {ex.Message}\n" +
                $"Source:  {ex.Source}\n" +
                $"Stack:\n{ex.StackTrace}\n" +
                $"================================================================\n\n");
        }
        catch
        {
            // 日志写入失败也吞掉，不能再抛了
        }
    }
}
