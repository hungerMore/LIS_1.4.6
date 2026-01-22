using IndustrialLocationSystem.Model;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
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

namespace IndustrialLocationSystem
{
    /// <summary>
    /// LogControl.xaml 的交互逻辑
    /// </summary>
    public partial class LogControl : UserControl
    {
        ScrollViewer scrollViewer;
        bool isActive;
        public LogControl()
        {
            InitializeComponent();
            this.Loaded += LogControl_Loaded;
            this.Unloaded += LogControl_Unloaded;
            var style = Application.Current.Resources["LogControlListBoxItem"] as System.Windows.Style;
            var data = Application.Current.Resources["ListItemDataTemplate"] as DataTemplate;
            LoglistView.SetValue(ItemsControl.ItemTemplateProperty, data);
            LoglistView.SetValue(ItemsControl.ItemContainerStyleProperty, style);
        }

        private void LogControl_Unloaded(object sender, RoutedEventArgs e)
        {
            isActive = false;
        }

        private void LogControl_Loaded(object sender, RoutedEventArgs e)
        {
            if (scrollViewer == null)
                scrollViewer = FindVisualChild<ScrollViewer>(LoglistView);
            isActive = true;
            if(LoglistView.Items.Count>0)
                LoglistView.ScrollIntoView(LoglistView.Items[LoglistView.Items.Count - 1]);



        }
        bool isScrollScheduled = false;
        public void BindingItemsSource(LogViewModel? logViewModel)
        {
            if (logViewModel == null)
                return;
            LoglistView.ItemsSource  = logViewModel.LogList;
            logViewModel.LogViewScrollToEnd += (() =>
            {
                if (isActive && LoglistView.Items.Count > 0 && !isScrollScheduled)
                {
                    isScrollScheduled = true;
                    Task.Delay(200).ContinueWith(_ =>
                    {
                        LoglistView.Dispatcher.Invoke(() =>
                        {
                            LoglistView.ScrollIntoView(LoglistView.Items[LoglistView.Items.Count - 1]);
                            isScrollScheduled = false;
                        });
                    });
                }

            });
        }

        private T FindVisualChild<T>(DependencyObject obj) where T : DependencyObject
        {
            if (obj != null)
            {
                for (int i = 0; i < VisualTreeHelper.GetChildrenCount(obj); i++)
                {
                    DependencyObject child = VisualTreeHelper.GetChild(obj, i);
                    if (child != null && child is T)
                    {
                        return (T)child;
                    }
                    T childItem = FindVisualChild<T>(child);
                    if (childItem != null) return childItem;
                }
            }
            return null;
        }


    }
}
