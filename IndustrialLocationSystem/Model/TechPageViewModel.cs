using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Messaging;
using CommunityToolkit.Mvvm.Messaging.Messages;
using IndustrialLocationSystem.Theme;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace IndustrialLocationSystem.Model
{
    public partial class TechPageViewModel : ObservableObject
    {
        public ObservableCollection<MenuItemViewModel>? MenuListViewModel;

        public TechParamsViewModel TechParamsViewModel;

        public List<PicViewModel> PicViewModels;

        public bool isSetROI;
        public TechPageViewModel()
        {
            MenuListViewModel = new()
            {
                new MenuItemViewModel(ILSTheme.GetString("menu_bjmb") ?? ""),
                new MenuItemViewModel(ILSTheme.GetString("menu_kssj") ?? ""),
                new MenuItemViewModel(ILSTheme.GetString("menu_szroi") ?? ""),
                new MenuItemViewModel(ILSTheme.GetString("menu_qxszroi") ?? ""),//tan：取消设置roi
                new MenuItemViewModel(ILSTheme.GetString("menu_jssj") ?? ""),
                new MenuItemViewModel(ILSTheme.GetString("menu_ynsz") ?? ""),
                new MenuItemViewModel(ILSTheme.GetString("menu_hssz") ?? ""),
                new MenuItemViewModel(ILSTheme.GetString("menu_bj") ?? ""),
                new MenuItemViewModel(ILSTheme.GetString("menu_positionbox") ?? "")   //位置框
            };
            TechParamsViewModel = new();
            PicViewModels = new();

            isSetROI = false;

            WeakReferenceMessenger.Default.UnregisterAll(this);
            WeakReferenceMessenger.Default.Register<ValueChangedMessage<int>, string>(this, "addmark", (_, m) =>
            {
                TechParamsViewModel.Sum = m.Value.ToString();
            });
        }

        public bool isActive;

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

        [ObservableProperty]
        private string? techState;
    }
}
