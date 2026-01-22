using NPOI.Util;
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
using TsLib;  //调用TsLib库

namespace IndustrialLocationSystem
{
    /// <summary>
    /// LicenseManageWindow.xaml 的交互逻辑
    /// </summary>
    public partial class LicenseManageWindow : Window
    {
        LicenseManager licenseManager;  //调用TsLib库
        bool loginWindow;

        public LicenseManageWindow(string MachineFinger, LicenseManager license, string message, bool next)  //调用TsLib库
        {
            InitializeComponent();

            FlowDocument mcFlowDoc = new FlowDocument();
            Paragraph para = new Paragraph();
            para.Inlines.Add(MachineFinger);
            mcFlowDoc.Blocks.Add(para);

            this.MachineFinger_richTextBox.Document= mcFlowDoc;

            grant_richTextBox.Focus();

            licenseManager = license;
            tips_Label.Content = $"提示：{message}，请先授权再登录";

            loginWindow = next;
        }

       
        //复制
        private void Button_Click_Copy(object sender, RoutedEventArgs e)
        {
            try
            {
                Clipboard.SetDataObject(new TextRange(this.MachineFinger_richTextBox.Document.ContentStart, this.MachineFinger_richTextBox.Document.ContentEnd).Text);
                MessageBox.Show("已复制");
                return;
            }
            catch(Exception ex)
            {
                LogHelper.Event_LogShow(ex.Message.ToString());
            }
            MessageBox.Show("复制失败，请手动复制");
        }

      
        //授权
        private void Button_Click_Grant(object sender, RoutedEventArgs e)
        {
            string license = new TextRange(this.grant_richTextBox.Document.ContentStart, this.grant_richTextBox.Document.ContentEnd).Text;
            if (string.IsNullOrEmpty(license) || string.IsNullOrWhiteSpace(license))
            {
                MessageBox.Show("授权码为空！");
                return;
            }

            var grantRes = licenseManager.Grant(license);

            if (grantRes.res < 0)
            {
                MessageBox.Show($"授权失败:{grantRes.message}");

            }
            else
            {
                MessageBox.Show("已授权");
                
                if (loginWindow)
                {
                    new LoginWindow().Show();
                }
                else
                {
                    new AdminWindow().Show();
                }

                this.Close();
            }
        }
    }
}
