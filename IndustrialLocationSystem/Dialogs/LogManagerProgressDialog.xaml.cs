using System;
using System.Collections.Generic;
using System.Linq;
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

namespace IndustrialLocationSystem.Dialogs
{
    /// <summary>
    /// LogManagerProgressDialog.xaml 的交互逻辑
    /// </summary>
    public partial class LogManagerProgressDialog : Window
    {
        public LogManagerProgressDialog(CancellationTokenSource cts)
        {
            InitializeComponent();
            _cts = cts;
        }
        private CancellationTokenSource _cts;
        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            _cts.Cancel(); // 触发取消操作
            this.Close();
        }

        public void UpdateProgress(double progress)
        {
            ProgressBar.Value = progress;
        }
    }
}
