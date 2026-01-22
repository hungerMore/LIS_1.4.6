using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ParamLib;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace IndustrialLocationSystem
{
    /// <summary>
    /// paramTighteningImageDeleteWindow.xaml 的交互逻辑
    /// </summary>
    public partial class paramTighteningImageDeleteWindow : Window
    {
        public paramTighteningImageDeleteWindow()
        {
            InitializeComponent();
            //this.DataContext = new paramTighteningImageDeleteWindowViewModel();
        }
    }


    public partial class paramTighteningImageDeleteWindowViewModel : ObservableObject
    {
        [ObservableProperty]
        private bool isAutoSave;
        [ObservableProperty]
        private string saveDays;

        partial void OnIsAutoSaveChanged(bool value)
        {
            Param.ModifyListAdd("Save", "IsAutoSave", value.ToString());
        }
        [RelayCommand]
        public void Handler(object value)
        {
            string title = "保存天数";
            if (Param.Estimate("int", ref title, saveDays, 1, 10000))
            {
                //Param.SaveTighteningImage.SaveDays=
                Param.ModifyListAdd("Save", "SaveDays", saveDays);
            }
            else
            {
                saveDays = Param.SaveTighteningImage.SaveDays.ToString();
            }

        }
        public paramTighteningImageDeleteWindowViewModel()
        {
            isAutoSave = Param.SaveTighteningImage.IsAutoSave;
            saveDays= Param.SaveTighteningImage.SaveDays.ToString();
        }

    }

}
