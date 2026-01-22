using IndustrialLocationSystem.Model;
using IndustrialLocationSystem.Theme;
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Windows;
using System.Windows.Controls;

namespace IndustrialLocationSystem.UI.Base;

public class BaseSubView : ContentControl
{
    public void CreateInContainer(ContentPresenter container)
    {
        container.Content = this;
    }
}

public class TabItemModel
{
    public BaseSubView SubView { get; init; }

    public Action<object>? ClickAction { get; set; }
}

public class TabManager
{
    private readonly Dictionary<object, TabItemModel> _tabSubViews = new();

    private readonly ContentPresenter _contentContainer;

    public TabManager(ContentPresenter container)
    {
        _contentContainer = container;
    }

    public void AddSubView(object key, BaseSubView subView, Action<object>? clickAction = null)
    {
        _tabSubViews.Add(key, new TabItemModel { SubView = subView, ClickAction = clickAction });
    }

    public bool IsInMainPage { get; set; } = true;
    public bool IsInTeachOrCalibPage { get; set; } = false;

    private BaseSubView? _previousTab;
    public BaseSubView? PreviousTab
    {
        get => _previousTab;
        private set
        {
            if (value == null || _previousTab == value)
                return;

            SetMainWindowMenuEnable(_previousTab, true);
            SetMainWindowMenuEnable(value, false);

            _previousTab = value;
        }
    }

    public void DisableCurrentTabMenu()
    {
        if (PreviousTab == null)
        {
            // 此时极有可能是在主界面
            PreviousTab = _tabSubViews[ILSTheme.GetString("menu_zjm")].SubView;
        }
        SetMainWindowMenuEnable(PreviousTab, false);
    }

    private static void SetMainWindowMenuEnable(BaseSubView? subView, bool enable)
    {
        SetMainWindowMenuEnable(subView?.GetType(), enable);
    }

    private static void SetMainWindowMenuEnable(Type? subViewType, bool enable)
    {
        if (subViewType == typeof(MainPage))
            MainWindowUIViewModel.Instance.IsMainMenuEnable = enable;
        else if (subViewType == typeof(CameraCalibrationControl))
            MainWindowUIViewModel.Instance.IsCameraCaliMenuEnable = enable;
        else if (subViewType == typeof(TeachPage))
            MainWindowUIViewModel.Instance.IsTechMenuEnable = enable;
        else if (subViewType == typeof(ParamNew1UserControl))
            MainWindowUIViewModel.Instance.IsParamSetMenuEnable = enable;
        else if (subViewType == typeof(SetParamControl))
            MainWindowUIViewModel.Instance.IsSetParamMenuEnable = enable;
        else if (subViewType == typeof(CommManageControl))
            MainWindowUIViewModel.Instance.IsCommManageMenuEnable = enable;
        else if (subViewType == typeof(ProjectUserControl))
            MainWindowUIViewModel.Instance.IsProjectManageMenuEnable = enable;
        else if (subViewType == typeof(RoleUserControl))
            MainWindowUIViewModel.Instance.IsRoleManageMenuEnable = enable;
        else if (subViewType == typeof(GunSetNewUserControl))
            MainWindowUIViewModel.Instance.IsGunTestMenuEnable = enable;
        else if (subViewType == typeof(GuideBasicSettings))
            MainWindowUIViewModel.Instance.IsBasicSettingsButtonEnabled = enable;
    }

    /// <summary>
    /// 导航按钮触发切换页面的功能
    /// </summary>
    public void OnMenuItemClick(object sender, RoutedEventArgs e)
    {
        if (!CheckClickParameters(sender, out var item, out var model))
            return;

        model.SubView?.CreateInContainer(_contentContainer);
        model.ClickAction?.Invoke(item);
        PreviousTab = model.SubView;
    }

    /// <summary>
    /// 导航按钮触发切换页面的功能，包含导航后的回调
    /// </summary>
    /// <remarks>
    /// 该方法使用与 <see cref="OnMenuItemClick"/> 不同的方法名，
    /// 是因为 Action 与 EventArgs 均为可为 null 的 class 类型，
    /// 所以在调用时如果第二个参数传入了 null，会引发歧义
    /// </remarks>
    public void OnMenuItemClickWithCallback(object sender, Action<Control?> callback)
    {
        if (!CheckClickParameters(sender, out var item, out var model))
            return;

        model.SubView?.CreateInContainer(_contentContainer);
        model.ClickAction?.Invoke(item);
        callback.Invoke(model.SubView);
        PreviousTab = model.SubView;
    }

    private bool CheckClickParameters(
        object sender,
        [NotNullWhen(true)] out MenuItem? menuItem,
        [NotNullWhen(true)] out TabItemModel? tabModel
    )
    {
        if (sender is not MenuItem item)
        {
            menuItem = null;
            tabModel = null;
            return false;
        }
        if (!_tabSubViews.TryGetValue(item.Header, out var model))
        {
            menuItem = item;
            tabModel = null;
            return false;
        }

        menuItem = item;
        tabModel = model;

        var header = item.Header.ToString();
        if (header != "主界面")
            IsInMainPage = false;
        IsInTeachOrCalibPage = header == "标定" || header == "示教" || header == "调试";

        return true;
    }

    public void InitSelected(object obj)
    {
        if (_tabSubViews.TryGetValue(obj, out TabItemModel? item))
        {
            item.SubView?.CreateInContainer(_contentContainer);
            item.ClickAction?.Invoke(obj);
        }
    }
}
