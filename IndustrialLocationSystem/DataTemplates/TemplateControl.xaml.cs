using IndustrialLocationSystem.DataTemplates.ViewModels;
using IndustrialLocationSystem.LogManager;
using IndustrialLocationSystem.Model;
using IndustrialLocationSystem.UI.Base;
using Microsoft.Extensions.DependencyInjection;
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
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace IndustrialLocationSystem.DataTemplates
{
    /// <summary>
    /// TemplateControl.xaml 的交互逻辑
    /// </summary>
    public partial class TemplateControl : BaseSubView
    {
        public TemplateControl(Menu item, MainWindowUIViewModel model)
        {
            InitializeComponent();

            var viewmodel = App.Current.ServiceProvider.GetRequiredService<TemplateManagerViewModel>();

            viewmodel._topMenu = item;

            viewmodel._viewModel = model;

            DataContext = viewmodel;
        }
    }
}
