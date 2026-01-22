@echo off
setlocal EnableDelayedExpansion

rem 获取系统的PATH环境变量
for %%I in ("%PATH:;=" "%") do (
    rem 在每个路径中搜索git.exe
    if exist "%%~I\git.exe" (
        echo Git found at: %%~I
        set "GitPath=%%~I\git.exe"
        goto FOUND
    )
)
if not exist git_path.txt (
    echo. > git_path.txt
    echo GitPath.txt file created. Please provide valid Git executable path inside the file.
    exit /b 1
)
if not defined GitPath (
if exist git_path.txt (
SET /P GitPath=<git_path.txt
if not defined GitPath (
            echo Invalid Git executable path in git_path.txt.
            exit /b 1
        )
REM 检查 GitPath 对应文件是否存在
        if not exist "!GitPath!" (
            type nul > git_path.txt
            echo Git executable not found at specified path in git_path.txt.
            exit /b 1
        )
)else (
        echo Git executable not found.
        exit /b 1
    )
)
:FOUND
rem 如果找到 git.exe，获取其短哈希值
for /f %%G in ('"%GitPath%" rev-parse HEAD --short HEAD') do set GITHASH=%%G

rem 写入到 C# 文件
(
    echo using System;
    echo public static class GitHash {
    echo    public static string Version = "%GITHASH%";
    echo }
) > gitcommit.cs
