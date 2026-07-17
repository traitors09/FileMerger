using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;

namespace FileMerger.Models;

public partial class FileItem : ObservableObject
{
    [ObservableProperty]
    private int _index;

    [ObservableProperty]
    private string _fileName = string.Empty;

    [ObservableProperty]
    private string _fullPath = string.Empty;

    [ObservableProperty]
    private long _fileSize;

    [ObservableProperty]
    private string _sizeDisplay = string.Empty;

    public FileItem() { }

    public FileItem(string filePath, int index)
    {
        FullPath = filePath;
        FileName = Path.GetFileName(filePath);
        Index = index;

        try
        {
            var info = new FileInfo(filePath);
            FileSize = info.Length;
            SizeDisplay = FormatSize(FileSize);
        }
        catch
        {
            FileSize = 0;
            SizeDisplay = "未知";
        }
    }

    public void RefreshIndex(int newIndex)
    {
        Index = newIndex;
    }

    private static string FormatSize(long bytes) => bytes switch
    {
        < 1024 => $"{bytes} B",
        < 1024 * 1024 => $"{bytes / 1024.0:F1} KB",
        < 1024 * 1024 * 1024 => $"{bytes / (1024.0 * 1024):F2} MB",
        _ => $"{bytes / (1024.0 * 1024 * 1024):F2} GB"
    };
}
