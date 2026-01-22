using IndustrialLocationSystem.Theme;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using TsLib;  //调用TsLib库，其中log功能不是必须的
using ParamLib; //调用ParamLib库
using System.Data;
using CommunityToolkit.Mvvm.ComponentModel;

namespace IndustrialLocationSystem.Model
{
    public partial class MainPageViewModel : ObservableObject
    {
        public ObservableCollection<MenuItemViewModel>? MenuListViewModel;

        public void Init()
        {
            MenuListViewModel = new();
            ProjectName = Param.Project; //调用ParamLib库
            Station = Param.Station; //调用ParamLib库
            Id = Param.productID; //调用ParamLib库

            //SplitterIsEnabled = Param.IsFreeLayout;
            //if (Param.IsFreeLayout)
            //    GunStateListFontSize = Param.gunStateListFontSize;
            //else
            //    GunStateListFontSize = 15;

            //GunStateListColumnWidth = GunStateListFontSize * 5;

            LoadMenuList();

        }

        public void Load()
        {
            Station = Param.Station; //调用ParamLib库
        }

        public void UpdateMenuList()
        {
            MenuListViewModel ??= new ObservableCollection<MenuItemViewModel>();

            if (Param.MainPageMenuList == null || Param.MainPageMenuList.Count <= 0) //调用ParamLib库
            {
                LoadMenuList();
                return;
            }

            var menuList = Param.MainPageMenuList.Where(i => i.isChecked).ToList(); //调用ParamLib库
            if (menuList.Count > 0) //调用ParamLib库
            {
                while (MenuListViewModel.Count > menuList.Count)
                {
                    MenuListViewModel.RemoveAt(MenuListViewModel.Count - 1);
                }

                // Update or add items to MenuListViewModel
                for (int i = 0; i < menuList.Count; i++)
                {
                    var key = menuList[i].Key;
                    var displayString = ILSTheme.GetString(key) ?? "";

                    if (MenuListViewModel.Count <= i)
                    {
                        MenuListViewModel.Add(new MenuItemViewModel(displayString, false, key));
                    }
                    else
                    {
                        if (!string.Equals(key, MenuListViewModel[i].Key))
                        {
                            MenuListViewModel[i] = new MenuItemViewModel(displayString, false, key);
                        }
                    }
                }
            }
            else
            {
                MenuListViewModel?.Clear();
            }
        }

        private void LoadMenuList()
        {
            if (MenuListViewModel == null)
                MenuListViewModel = new ObservableCollection<MenuItemViewModel>();
            MenuListViewModel.Clear();
            if (Param.MainPageMenuList != null && Param.MainPageMenuList.Count > 0) //调用ParamLib库
            {
                foreach (var item in Param.MainPageMenuList) //调用ParamLib库
                {
                    if (item.isChecked)
                        MenuListViewModel.Add(new MenuItemViewModel(ILSTheme.GetString(item.Key) ?? "", false, item.Key));
                }
            }
            // TODO: 不确定什么时候会进入这个分支，有待观察
            else
            {
                MenuListViewModel.Add(new MenuItemViewModel(ILSTheme.GetString("menu_llpc") ?? "", false, "menu_llpc"));
                MenuListViewModel.Add(new MenuItemViewModel(ILSTheme.GetString("menu_t_zhi") ?? "", false, "menu_t_zhi"));
                MenuListViewModel.Add(new MenuItemViewModel(ILSTheme.GetString("menu_gbdwms") ?? "", false, "menu_gbdwms"));
            }
        }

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

        public void SetName(string oldName, string name)
        {
            try
            {
                var models = MenuListViewModel.Where(x => x.Name == oldName);

                if (models != null && models.FirstOrDefault() != null)
                {
                    models.FirstOrDefault().Name = name;
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);  //调用TsLib库
            }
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

        public bool isActive;

        #region label

        [ObservableProperty]
        private string? deviation;

        [ObservableProperty]
        private string? id;

        [ObservableProperty]
        private string? station;

        [ObservableProperty]
        private string? projectName;

        [ObservableProperty]
        private string? userInfo;

        [ObservableProperty]
        private string? userName;

        [ObservableProperty]
        private string? userRole;

        #endregion

        [ObservableProperty]
        private bool isLocationModeOn;

        [ObservableProperty]
        private int gunStateListFontSize;

        [ObservableProperty]
        private int gunStateListColumnWidth;

        [ObservableProperty]
        private bool splitterIsEnabled;

        [ObservableProperty]
        private string bottomBarText;

        [ObservableProperty]
        private string bottomBarDiskText;
    }
}
