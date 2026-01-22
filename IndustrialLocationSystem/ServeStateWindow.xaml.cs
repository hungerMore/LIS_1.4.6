using CommunityToolkit.Mvvm.Messaging;
using IndustrialLocationSystem.Model;
using IndustrialLocationSystem.Utils;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using ParamLib;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Data;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection.Metadata;
using System.Runtime.Intrinsics.Arm;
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
using TsLib;
using TsLib.ProcessControl.Communication;


namespace IndustrialLocationSystem
{
    /// <summary>
    /// ServeState.xaml 的交互逻辑
    /// </summary>
    public partial class ServeStateWindow : Window
    {
        ServeStateNewViewModel view = new ServeStateNewViewModel();
        public ServeStateWindow()
        {
            InitializeComponent();
            this.DataContext = view;
        }

        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            view.StopTimer();
        }
    }
}
