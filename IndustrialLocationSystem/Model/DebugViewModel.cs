using CommunityToolkit.Mvvm.ComponentModel;
using IndustrialLocationSystem.Theme;
using ParamLib;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Runtime.InteropServices;

namespace IndustrialLocationSystem.Model;

public partial class DebugViewModel : ObservableObject
{
    [DllImport(@"pose_multi.dll", EntryPoint = "genModelImage")]
    extern public static int genModelImagegenModelImage(byte[] color_one, byte[] color_two, char[] path);

    #region CamID

    public ObservableCollection<string>? CamIDList { get; set; }

    [ObservableProperty]
    private string? selectedCamID;

    #endregion

    [ObservableProperty]
    private string? xText;

    [ObservableProperty]
    private string? yText;

    [ObservableProperty]
    private string? zText;

    public void LoadCamList()
    {
        if (Param.CamList.Count > 0) //调用ParamLib库
        {
            if (CamIDList == null)
                CamIDList = new();
            else
                CamIDList.Clear();

            SelectedCamID = null;

            foreach (var item in Param.CamList) //调用ParamLib库
            {
                CamIDList!.Add(item.CamSn.ToString());
            }

            SelectedCamID = CamIDList.FirstOrDefault();
        }
    }

    public ObservableCollection<MenuItemViewModel>? MenuListViewModel = new()
    {
        new MenuItemViewModel(ILSTheme.GetString("") ?? "", false)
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
}
