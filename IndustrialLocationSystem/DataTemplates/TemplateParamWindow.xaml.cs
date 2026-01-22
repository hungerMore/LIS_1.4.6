using IndustrialLocationSystem.DataTemplates.ViewModels;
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

namespace IndustrialLocationSystem.DataTemplates
{
    /// <summary>
    /// TemplateParamWindow.xaml 的交互逻辑
    /// </summary>
    public partial class TemplateParamWindow : Window
    {
        public TemplateParamWindow()
        {
            InitializeComponent();
        }

        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {

            TemplateViewModel viewModel = DataContext as TemplateViewModel;
            //do save
            viewModel.Save();

            this.Hide();

            e.Cancel = true;
        }

        
    }
}
