# 文件合并工具 - 开发完成

## 技术方案
- **C# WPF (.NET 10)** 桌面应用
- **MVVM 架构**（CommunityToolkit.Mvvm）
- 深色主题 + 毛玻璃效果 UI

## 核心功能
| 功能 | 实现方式 |
|---|---|
| 添加文件 | 拖拽文件到窗口 / 点击按钮 + OpenFileDialog |
| 排序 | 列表内拖拽重排 + 上下移动按钮 |
| 合并 | 流式二进制拼接 + SaveFileDialog 自选保存位置 |
| 清空 | 一键清空所有文件 |

## 项目结构
```
FileMerger/
├── Models/FileItem.cs          # 文件条目（名称/路径/大小/序号）
├── ViewModels/MainViewModel.cs  # 核心业务逻辑
├── MainWindow.xaml              # 主界面（暗色主题 + 自定义标题栏）
├── MainWindow.xaml.cs           # 拖放事件处理
├── Converters.cs                # Bool ↔ Visibility 转换器
├── App.xaml                     # 全局样式（按钮/滚动条）
└── publish.bat                  # 发布脚本 → 单 exe
```

## 发布
运行 `publish.bat` → 生成 `publish/FileMerger.exe`（自包含单文件，无需 .NET 运行时）
