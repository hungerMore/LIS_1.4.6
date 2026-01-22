using CommunityToolkit.Mvvm.ComponentModel;
using IndustrialLocationSystem.Theme;
using System;
using System.Collections.ObjectModel;
using TsLib; //调用TsLib库，其中log功能不是必须的

namespace IndustrialLocationSystem.Model
{
    public partial class GunTestViewModel : CommunityToolkit.Mvvm.ComponentModel.ObservableObject
    {
        public ObservableCollection<MenuItemViewModel>? MenuListViewModel;

        public GunTestViewModel()
        {
            Init();
        }

        public void Init()
        {
            MenuListViewModel = new()
            {
                new MenuItemViewModel(ILSTheme.GetString("menu_StartConnect") ?? ""),
                new MenuItemViewModel(ILSTheme.GetString("menu_Open") ?? ""),
                new MenuItemViewModel(ILSTheme.GetString("menu_UpdatePset") ?? ""),
                new MenuItemViewModel(ILSTheme.GetString("menu_SwitchPset") ?? "")
            };
        }

        public void SetName(int i, string name)
        {
            try
            {
                var model = MenuListViewModel?[i];

                if (model != null)
                {
                    model.Name = name;
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error); //调用TsLib库
            }
        }

        public void SetName(string name)
        {
            SetName(0, name);
        }
    }
}
