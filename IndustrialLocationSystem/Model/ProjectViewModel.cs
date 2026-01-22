using System;
using System.Collections.ObjectModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using IndustrialLocationSystem.Theme;
using ParamLib;
using TsLib; //调用TsLib库，其中log功能不是必须的

namespace IndustrialLocationSystem.Model
{
    public partial class ProjectViewModel : CommunityToolkit.Mvvm.ComponentModel.ObservableObject
    {
        public ObservableCollection<MenuItemViewModel>? MenuListViewModel;

        [ObservableProperty]
        private ObservableCollection<ProjectInfo> projectList = new();

        public ProjectViewModel()
        {
            Init();
        }

        public void Init()
        {
            MenuListViewModel = new()
            {
                new MenuItemViewModel(ILSTheme.GetString("menu_projectAdd") ?? ""),
                new MenuItemViewModel(ILSTheme.GetString("menu_projectCopy") ?? "")
            };
            //MenuListViewModel.Add(new MenuItemViewModel(ILSTheme.GetString("menu_projectSave") ?? ""));
        }

        public void SetName(string name)
        {
            try
            {
                var model = MenuListViewModel?.FirstOrDefault();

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

        public void SetNameByIndex(int index, string name)
        {
            try
            {
                var model = MenuListViewModel?[index];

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
    }

    public partial class ProjectInfo : CommunityToolkit.Mvvm.ComponentModel.ObservableObject
    {
        [ObservableProperty]
        private int iD;

        [ObservableProperty]
        private string? name; //工程名称

        [ObservableProperty]
        private bool nameModify; //修改标志

        [ObservableProperty]
        private string? remark; //备注

        [ObservableProperty]
        private bool remarkModify; //修改标志

        private bool deleteIsEnble; //修改标志

        public bool DeleteIsEnble
        {
            get
            {
                deleteIsEnble = this.Name != Param.Project;
                return deleteIsEnble;
            }
            set => SetProperty(ref deleteIsEnble, value);
        }
    }
}
