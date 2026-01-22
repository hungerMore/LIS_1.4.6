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

using System.IO;

using TsLib;  //调用TsLib库，其中log功能不是必须的
using ParamLib; //调用ParamLib库

using IndustrialLocationSystem.Model;
using IndustrialLocationSystem.Theme;


namespace IndustrialLocationSystem
{
    /// <summary>
    /// CreateProjectWindow.xaml 的交互逻辑
    /// </summary>
    public partial class LoadProjectWindow : Window
    {
        MainWindowUIViewModel Mainmodel;

        public LoadProjectWindow(MainWindowUIViewModel model)
        {
            InitializeComponent();

            Mainmodel = model;

            List<string> list = Mainmodel.MainControl.GetProjectList();//
            for (int i = 0; i < list.Count; i++)
            {
                this.ComboBox_ProjectList.Items.Add(list[i]);
            }
            
            this.ComboBox_ProjectList.SelectedValue = Param.Project; //调用ParamLib库
        }

       
        private void Button_Click_Cancle(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            this.DragMove();
            e.Handled = true;
        }

        private void Button_LoadProject_Click(object sender, RoutedEventArgs e)
        {
            Mainmodel.MainControl.Clearjiexu();
            Param.CopyIniToProject();

            if (!Mainmodel.MainControl.LoadProject(this.ComboBox_ProjectList.Text))
            {
                LogHelper.Event_LogShow("加载工程，读取示教数据失败！", true);  //调用TsLib库
            }
           
            Mainmodel.MainPageViewModel.ProjectName = this.ComboBox_ProjectList.Text;

            //Mainmodel.MainControl.InitMain();
            
            Param.IsChangeProject = true;
            Mainmodel._tabManager.OnMenuItemClick(new MenuItem() { Header = ILSTheme.GetString("menu_zjm") ?? "主界面" }, null);
            
            string Str_Path = Param.configPath + "\\Vision_Configs\\" + Param.Project + "\\";
            if (!Directory.Exists(Str_Path))
            {
                Directory.CreateDirectory(Str_Path);
            }

            string tagetPath = Str_Path + "Setup.ini";
            if (!File.Exists(tagetPath))
            {
                File.Copy(Param.iniFileSrc, tagetPath);
                IniSysToolWrapper initarget = new IniSysToolWrapper(tagetPath);
                initarget.IniWriteValue("Config", "project", Param.Project);
                //initarget.IniWriteValue("Login", "logName", Param.LogName);
                File.Copy(tagetPath, Param.configPath + "\\Setup.ini", true);
                File.Copy(tagetPath, Param.iniFileBackup, true);
            }
            else
            {
                File.Copy(tagetPath, Param.configPath + "\\Setup.ini", true);
                File.Copy(tagetPath, Param.iniFileBackup, true);
            }

            Task.Run(() => {
                if (Param.IsChangeProject)
                {
                    Param.ReNew();
                    Mainmodel.MainControl.UpdateMainPageControlNum?.Invoke();
                    Mainmodel.MainControl.LoadData();
                    if (Param.IsNeedReConnectCamera)
                    {
                        Param.IsNeedReConnectCamera = false;
                        Mainmodel.MainControl.updatecameraParam();
                    }
                    else
                    {
                        Mainmodel.MainControl?.DoStop();
                        Mainmodel.MainControl.prostate = ProState.Offset;
                        Mainmodel.MainControl.b_Clear = true;
                        GlobalData.publicData.b_Depth = true;
                        Mainmodel.MainControl.DoStart();
                    }
                    Mainmodel.MainControl.UpdateAllCameraParam();
                    Mainmodel.MainControl.UpdateLocateParam();
                }
            });
            
            
            this.Close();
        }
    }
}
