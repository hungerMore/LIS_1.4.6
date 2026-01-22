using IndustrialLocationSystem.LogManager;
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
using System.Windows.Shapes;

namespace IndustrialLocationSystem.DataQuery
{
    /// <summary>
    /// DataQueryWindow.xaml 的交互逻辑
    /// </summary>
    public partial class DataQueryWindow : Window
    {
        public bool IsCancel = true;

        public DataQueryWindow()
        {
            InitializeComponent();

            var dataContext = App.Current.ServiceProvider.GetRequiredService<DataQueryViewModel>();

            dataContext.dataGrid = datagrid;

            DataContext = dataContext;
        }

        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            //if (IsCancel == true)
            //{
            //    this.Hide();
            //    e.Cancel = IsCancel;
            //}
        }
    }
}
