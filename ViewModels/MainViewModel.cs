using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FileMerger.Models;
using FileMerger.Views;
using Microsoft.Win32;

namespace FileMerger.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private Window? _ownerWindow;

    [ObservableProperty]
    private ObservableCollection<FileItem> _files = [];

    [ObservableProperty]
    private string _statusText = "拖拽文件到此处，或点击「添加文件」";

    [ObservableProperty]
    private string _totalSizeDisplay = string.Empty;

    [ObservableProperty]
    private int _fileCount;

    [ObservableProperty]
    private bool _isDraggingOver;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanMerge))]
    private bool _hasFiles;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanMerge))]
    [NotifyPropertyChangedFor(nameof(IsNotMerging))]
    private bool _isMerging;

    public bool CanMerge => HasFiles && !IsMerging;
    public bool IsNotMerging => !IsMerging;

    public void SetOwner(Window owner)
    {
        _ownerWindow = owner;
        Debug.WriteLine($"[ViewModel] Owner set: {_ownerWindow != null}");
    }

    [RelayCommand]
    private void AddFiles()
    {
        Debug.WriteLine("[ViewModel] AddFiles() called");

        var dialog = new OpenFileDialog
        {
            Title = "选择要合并的文件",
            Multiselect = true,
            Filter = "所有文件|*.*"
        };

        // _ownerWindow 可能在 Loaded 事件前为 null，此时传 null 也可以
        var result = _ownerWindow != null ? dialog.ShowDialog(_ownerWindow) : dialog.ShowDialog();
        Debug.WriteLine($"[ViewModel] OpenFileDialog result: {result}");

        if (result == true)
        {
            foreach (var filePath in dialog.FileNames)
            {
                AddFile(filePath);
            }
        }
    }

    [RelayCommand]
    private void ClearAll()
    {
        Files.Clear();
        RefreshAll();
        StatusText = "拖拽文件到此处，或点击「添加文件」";
    }

    [RelayCommand]
    private void RemoveFile(FileItem item)
    {
        Files.Remove(item);
        RefreshAll();
    }

    [RelayCommand]
    private void MoveUp(FileItem item)
    {
        var idx = Files.IndexOf(item);
        if (idx > 0)
        {
            Files.Move(idx, idx - 1);
            RefreshAll();
        }
    }

    [RelayCommand]
    private void MoveDown(FileItem item)
    {
        var idx = Files.IndexOf(item);
        if (idx < Files.Count - 1)
        {
            Files.Move(idx, idx + 1);
            RefreshAll();
        }
    }

    [RelayCommand(CanExecute = nameof(CanMerge))]
    private async Task MergeFiles()
    {
        Debug.WriteLine($"[ViewModel] MergeFiles() called, Files.Count={Files.Count}, CanMerge={CanMerge}");

        if (Files.Count == 0)
        {
            StatusText = "没有文件可以合并";
            MessageWindow.ShowWarning("请先添加要合并的文件", "提示");
            return;
        }

        var dialog = new SaveFileDialog
        {
            Title = "选择合并文件的保存位置",
            Filter = "所有文件|*.*",
            FileName = "merged_output"
        };

        // _ownerWindow null 安全处理
        var result = _ownerWindow != null ? dialog.ShowDialog(_ownerWindow) : dialog.ShowDialog();
        Debug.WriteLine($"[ViewModel] SaveFileDialog result: {result}, FileName: {dialog.FileName}");

        if (result != true)
        {
            StatusText = "已取消合并";
            return;
        }

        var outputPath = dialog.FileName;

        // 从 UI 线程安全地拍一份快照
        var snapshot = Files.Select(f => f.FullPath).ToList();
        var fileCount = snapshot.Count;
        var totalSize = TotalSizeDisplay;

        IsMerging = true;
        StatusText = "正在合并文件中...";

        try
        {
            await Task.Run(() => MergeBinary(snapshot, outputPath));

            IsMerging = false;
            StatusText = "合并完成!";

            MessageWindow.ShowSuccess(
                $"文件数量: {fileCount} 个\n" +
                $"总大小: {totalSize}\n" +
                $"输出位置: {outputPath}",
                "合并完成");
        }
        catch (Exception ex)
        {
            IsMerging = false;
            StatusText = $"合并失败 — {ex.Message}";

            Debug.WriteLine($"[ViewModel] Merge error: {ex}");

            MessageWindow.ShowError(
                $"{ex.Message}\n\n" +
                "可能原因:\n" +
                "· 源文件已被删除或移动\n" +
                "· 目标路径无写入权限\n" +
                "· 磁盘空间不足\n" +
                "· 文件被其他程序占用",
                "合并失败");
        }
    }

    public void HandleFilesDrop(string[] filePaths)
    {
        foreach (var path in filePaths)
        {
            if (File.Exists(path))
                AddFile(path);
        }
    }

    public void MoveItem(int fromIndex, int toIndex)
    {
        if (fromIndex < 0 || fromIndex >= Files.Count ||
            toIndex < 0 || toIndex >= Files.Count)
            return;

        Files.Move(fromIndex, toIndex);
        RefreshAll();
    }

    private void AddFile(string filePath)
    {
        var item = new FileItem(filePath, Files.Count + 1);
        Files.Add(item);
        RefreshAll();
        StatusText = $"已添加 {Files.Count} 个文件";
    }

    private void RefreshAll()
    {
        FileCount = Files.Count;
        HasFiles = Files.Count > 0;

        long totalSize = 0;
        for (int i = 0; i < Files.Count; i++)
        {
            Files[i].RefreshIndex(i + 1);
            totalSize += Files[i].FileSize;
        }
        TotalSizeDisplay = FormatSize(totalSize);

        // 显式刷新 MergeFilesCommand 的 CanExecute
        MergeFilesCommand.NotifyCanExecuteChanged();
    }

    private static void MergeBinary(List<string> filePaths, string outputPath)
    {
        using var output = File.Create(outputPath);
        foreach (var path in filePaths)
        {
            using var input = File.OpenRead(path);
            input.CopyTo(output);
        }
    }

    private static string FormatSize(long bytes) => bytes switch
    {
        < 1024 => $"{bytes} B",
        < 1024 * 1024 => $"{bytes / 1024.0:F1} KB",
        < 1024 * 1024 * 1024 => $"{bytes / (1024.0 * 1024):F2} MB",
        _ => $"{bytes / (1024.0 * 1024 * 1024):F2} GB"
    };
}
