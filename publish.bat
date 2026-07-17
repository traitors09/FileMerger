@echo off
chcp 65001 >nul
echo ============================================
echo   文件合并工具 - 发布脚本
echo ============================================
echo.

echo [1/2] 正在发布单文件 exe...

dotnet publish -c Release -r win-x64 --self-contained true ^
    -p:PublishSingleFile=true ^
    -p:IncludeNativeLibrariesForSelfExtract=true ^
    -p:EnableCompressionInSingleFile=true ^
    -p:DebugType=none ^
    -p:DebugSymbols=false ^
    -o ./publish

if %ERRORLEVEL% NEQ 0 (
    echo.
    echo ❌ 发布失败！
    pause
    exit /b 1
)

echo.
echo [2/2] 完成！
echo.
echo 📦 输出位置: %CD%\publish\FileMerger.exe
echo.

:: 显示文件大小
for %%A in ("%CD%\publish\FileMerger.exe") do (
    set size=%%~zA
    set /a sizeMB=!size!/1048576
    echo 📏 文件大小: !sizeMB! MB
)

echo.
echo ✅ 可以把这个 exe 复制给任何人使用，无需安装 .NET 运行时。
pause
