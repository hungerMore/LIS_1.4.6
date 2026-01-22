using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq.Expressions;
using System.Runtime.CompilerServices;

namespace IndustrialLocationSystem.Model;

/*
 * 当前 ObservableObject 类存在一些问题和改进空间：
 * 
 * 1. 使用 Dictionary 存储字段的性能显著低于直接对于字段的访问，且线程不安全
 * 2. GetProperty<T> 与 SetProperty<T> 方法每次使用都可能会产生拆箱装箱开销
 * 3. SetProperty<T> 方法拒绝将一个属性设为 null
 * 4. 在 TsLib/MainControl.cs 中存在一个基本一样的拷贝
 */

public abstract class ObservableObjectOld : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    private readonly Dictionary<string, object> _backingFieldValues = new Dictionary<string, object>();

    /// <summary>
    /// Gets a property value from the internal backing field
    /// </summary>
    protected T? GetProperty<T>([CallerMemberName] string? propertyName = null)
    {
        if (propertyName == null)
        {
            throw new ArgumentNullException(nameof(propertyName));
        }

       if (_backingFieldValues.TryGetValue(propertyName, out object? value))
        {
            return (T)value;
        }

        return default(T);
    }

    /// <summary>
    /// Saves a property value to the internal backing field
    /// </summary>
    protected bool SetProperty<T>(T newValue, [CallerMemberName] string? propertyName = null)
    {
        if (propertyName == null)
        {
            throw new ArgumentNullException(nameof(propertyName));
        }

        if (IsEqual(GetProperty<T>(propertyName), newValue)) return false;
        if(newValue != null)
            _backingFieldValues[propertyName] = newValue;
        OnPropertyChanged(propertyName);
        return true;
    }

    /// <summary>
    /// Sets a property value to the backing field
    /// </summary>
    protected bool SetProperty<T>(ref T field, T newValue, [CallerMemberName] string? propertyName = null)
    {
        if (IsEqual(field, newValue)) return false;
        field = newValue;
        OnPropertyChanged(propertyName);
        return true;
    }

    protected virtual void OnPropertyChanged<T>(Expression<Func<T>> selectorExpression)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(GetNameFromExpression(selectorExpression)));
    }

    protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    private static bool IsEqual<T>(T field, T newValue)
    {
        // Alternative: EqualityComparer<T>.Default.Equals(field, newValue);
        return Equals(field, newValue);
    }

    private static string GetNameFromExpression<T>(Expression<Func<T>> selectorExpression)
    {
        var body = (MemberExpression)selectorExpression.Body;
        var propertyName = body.Member.Name;
        return propertyName;
    }
}
