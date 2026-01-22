using IndustrialLocationSystem.Model;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
//using TsLib;  //不需要了

namespace IndustrialLocationSystem
{
    /// <summary>
    /// LogWindow.xaml 的交互逻辑
    /// </summary>
    public partial class LogWindow : Window
    {
        MainWindowUIViewModel? _viewModel;
        public LogWindow()
        {
            InitializeComponent();
            logControl.BindingItemsSource(_viewModel?.LogViewModel);

        }

        public LogWindow(MainWindowUIViewModel model)
        {
            InitializeComponent();
                  
            _viewModel = model;
            logControl.BindingItemsSource(_viewModel?.LogViewModel);

        }

        private void ScrollViewer_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
        {
            var eventArg = new MouseWheelEventArgs(e.MouseDevice, e.Timestamp, e.Delta);
            eventArg.RoutedEvent = UIElement.MouseWheelEvent;
            eventArg.Source = sender;
        }
    }
}
