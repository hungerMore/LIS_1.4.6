using Org.BouncyCastle.Asn1.Cmp;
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

namespace IndustrialLocationSystem.Dialogs
{
    /// <summary>
    /// GunErrorWindow.xaml 的交互逻辑
    /// </summary>
    public partial class GunErrorWindow : Window
    {
        private static GunErrorWindow _GunErrorWindowInstance;
        public static GunErrorWindow GunErrorWindowInstance
        {
            get {
                if (_GunErrorWindowInstance == null)
                    _GunErrorWindowInstance = new GunErrorWindow();
                return _GunErrorWindowInstance; }
            set { _GunErrorWindowInstance = value; }
        }

        public GunErrorWindow()
        {
            InitializeComponent();
        }

        public void UpdateContent(string str)
        {
            this.content.Text = str;
        }

        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            GunErrorWindowInstance = null;
        }
    }
}
