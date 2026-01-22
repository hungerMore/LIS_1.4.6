using CommunityToolkit.Mvvm.ComponentModel;
using NLog;
using NLog.Config;
using NLog.Targets;
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;

namespace IndustrialLocationSystem.Model;

/// <summary>
/// 一个自定义的ObservableObject类，当属性传入新值为空时，触发通知，但不执行赋值操作
/// </summary>
public abstract class TraceNullObservableObject : ObservableObject
{
    protected const string LogDir = @"D:\Log_File\NullPropLog\";
    protected static readonly string LogPath = Path.Combine(LogDir, $"NullPropLog-{DateTime.Today:yyyy-MM-dd}.txt");
    private static readonly object logLock = new();

    protected bool SetPropertyIgnoreNull<T>(ref T oldValue, T? newValue, [CallerMemberName] string? propertyName = null)
    {
        if (newValue == null)
        {
            // 按照原版 TsLib/MainControl.cs/ObservableObject 中的实现
            // 即使传入的新值为空，也会触发通知，但不执行赋值操作
            OnPropertyChanged(propertyName);
            LogInfo($"{this.GetType().Name}.{propertyName}传入的新值为null。堆栈信息：\n" + GetTrace());
            return true;
        }

        return SetProperty(ref oldValue, newValue, propertyName);
    }

    static TraceNullObservableObject()
    {
        if (!Directory.Exists(LogDir))
        {
            Directory.CreateDirectory(LogDir);
        }
    }

    protected static void LogInfo(string message)
    {
        lock (logLock)
        {
            File.AppendAllText(LogPath, $"[{DateTime.Now:HH:mm:ss.fff}] {message}\n");
        }
    }

    protected static string GetTrace()
    {
        var trace = new StackTrace(true);
        var sb = new StringBuilder();

        foreach (var frame in trace.GetFrames().Skip(1))
        {
            if (frame == null) continue;
            var type = frame.GetMethod()?.DeclaringType?.Name;
            var method = frame.GetMethod()?.Name;
            var filepath = frame.GetFileName();
            var filename = Path.GetFileName(filepath);
            var line = frame.GetFileLineNumber();

            if (string.IsNullOrEmpty(filename))
                break;

            //Console.WriteLine($"{type}.{method} in {filename}:{line}");
            sb.AppendLine($"\t{type}.{method} in {filename}:{line}");
        }

        return sb.ToString();
    }
}
