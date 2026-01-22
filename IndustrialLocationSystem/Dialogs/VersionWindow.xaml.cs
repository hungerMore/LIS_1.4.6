using IndustrialLocationSystem.Model;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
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
    /// VersionWindow.xaml 的交互逻辑
    /// </summary>
    public partial class VersionWindow : Window
    {
        MainWindowUIViewModel? MainWindowUIViewModel;
        public VersionWindow(string text, MainWindowUIViewModel? model)
        {
            InitializeComponent();
            VersionTxt.Text = text;

            MainWindowUIViewModel = model;
            UICompileTime.Text = MainWindowUIViewModel.MainControl.GetUICompileVersion();
            DLLCompileTime.Text = MainWindowUIViewModel.MainControl.GetDLLCompileVersion();
            DLLCommitHash.Text = MainWindowUIViewModel.MainControl.GetDLLHash();
            try
            {
                ILSCommitHash.Text = GitHash.Version;
            }
            catch 
            {
                ILSCommitHash.Text = "unknown";
            }
            this.DataContext = MainWindowUIViewModel.VersionModel;
        }


        private void Button_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }
}
