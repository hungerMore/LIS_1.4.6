using CommunityToolkit.Mvvm.ComponentModel;
using IndustrialLocationSystem.Theme;
using ParamLib;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using TsLib;
using LogHelper = TsLib.LogHelper;

namespace IndustrialLocationSystem.Model;

public partial class CalibrationViewModel : CommunityToolkit.Mvvm.ComponentModel.ObservableObject
{
    #region CamID

    public ObservableCollection<string>? CamIDList { get; set; }

    [ObservableProperty]
    private string? selectedCamID;

    #endregion

    public void LoadCamList()
    {
        try
        {
            if (Param.CamList.Count > 0) //调用ParamLib库
            {
                if (CamIDList == null)
                    CamIDList = new();
                else
                    CamIDList?.Clear();
                SelectedCamID = null;

                foreach (var item in Param.CamList) //调用ParamLib库
                {
                    CamIDList?.Add(item.CamSn.ToString());
                }

                SelectedCamID = CamIDList?.FirstOrDefault();
            }
        }
        catch (Exception ex)
        {
            LogHelper.Event_LogShow("标定界面加载相机报错：" + ex.Message.ToString(), logLevel: LogLevel.Error);

        }
    }

    public ObservableCollection<MenuItemViewModel>? MenuListViewModel { get; } = new()
    {
        new MenuItemViewModel(ILSTheme.GetString("menu_StartCali"), false),
        new MenuItemViewModel(ILSTheme.GetString("menu_StopCali"), false)
    };

    public int GetMenuIndex(string? name)
    {
        if (string.IsNullOrEmpty(name) || MenuListViewModel == null)
            return -1;

        IEnumerable<MenuItemViewModel>? models = MenuListViewModel.Where(x => String.Equals(x.Name, name));
        if (models != null)
        {
            var model = models.FirstOrDefault();

            if (model != null)
            {
                return MenuListViewModel.IndexOf(model);
            }
        }
        return -1;

    }

    public void SetButtonEnable(string? name, bool enable)
    {
        if (string.IsNullOrEmpty(name))
            return;
        IEnumerable<MenuItemViewModel>? models = MenuListViewModel?.Where(x => String.Equals(x.Name, name));
        if (models != null)
        {
            var model = models.FirstOrDefault();
            if (model != null)
                model.IsEnable = enable;
        }
    }

    [ObservableProperty]
    private string? xText;

    [ObservableProperty]
    private string? yText;

    [ObservableProperty]
    private string? zText;
}
