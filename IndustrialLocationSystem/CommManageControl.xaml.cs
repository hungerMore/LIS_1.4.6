using IndustrialLocationSystem.CSharpScript;
using IndustrialLocationSystem.Model;
using IndustrialLocationSystem.Theme;
using IndustrialLocationSystem.UI.Base;
using Microsoft.Win32;
using ParamLib;
using System;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using TsLib;
using TsLib.ProcessControl.Communication;
using TsLib.ProcessControl.Process;
using CommandManager = IndustrialLocationSystem.UI.Base.CommandManager;

namespace IndustrialLocationSystem
{
    /// <summary>
    /// CommManageControl.xaml 的交互逻辑
    /// </summary>
    public partial class CommManageControl : BaseSubView
    {
        Menu _topMenu;
        MainWindowUIViewModel? _viewModel;
        CommViewModel _recordCommViewModel;

        public CommManageControl(Menu item, MainWindowUIViewModel model)
        {
            InitializeComponent();

            _viewModel = model;
            _topMenu = item;
            _recordCommViewModel = new CommViewModel();
            this.Loaded += CommManageControl_Loaded;
            this.Unloaded += CommManageControl_Unloaded;
        }

        private void CommManageControl_Unloaded(object sender, RoutedEventArgs e)
        {
            try
            {
                _topMenu.ItemsSource = null;
                _topMenu?.Items?.Clear();
                _topMenu.CommandBindings.Clear();
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error); //调用TsLib库
            }
        }

        private void CommManageControl_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                _viewModel.MainControl.InitComm();
                _topMenu?.Items?.Clear();
                _topMenu.ItemsSource = _viewModel.CommViewModel.MenuListViewModel;

                //加载通讯列表
                _viewModel.CommViewModel.GetCommInfoList();
                _recordCommViewModel.GetCommInfoList();

                //绑定数据
                CommListView.ItemsSource = _viewModel.CommViewModel.CommInfoList;

                //绑定事件
                _topMenu.CommandBindings.Add(new CommandBinding(CommandManager.Menu_ItemOnSelectedCommand, OnClicMenuItemHandler));

                CommTemplateChanged();
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error); //调用TsLib库
            }
        }

        public void CommTemplateChanged()
        {
            EnbleItemByIndex(0, !Param.CommTemplateSwitch);
            EnbleItemByIndex(1, !Param.CommTemplateSwitch);
            EnbleItemByIndex(2, !Param.CommTemplateSwitch);
            EnbleItemByIndex(3, !Param.CommTemplateSwitch);
            EnbleItemByIndex(4, !Param.CommTemplateSwitch);
            EnbleItemByIndex(5, Param.CommTemplateSwitch);
            CommListView.IsEnabled = !Param.CommTemplateSwitch;
        }

        public void EnbleItemByIndex(int index, bool isEnable)
        {
            var menu = _topMenu.ItemContainerGenerator.ContainerFromIndex(index) as MenuItem;
            if (menu != null && _viewModel != null && _viewModel.ProjectViewModel != null)
            {
                Dispatcher.Invoke(() =>
                {
                    menu.IsEnabled = isEnable;
                });
            }
        }

        private void OnClicMenuItemHandler(object sender, ExecutedRoutedEventArgs e)
        {
            try
            {
                if (e.Parameter is MenuItemViewModel model && _viewModel != null && _viewModel.MainControl != null)
                {
                    if (String.Equals(model.Name, ILSTheme.GetString("menu_commAdd")))//新增
                    {
                        CommAdd();
                    }
                    else if (String.Equals(model.Name, ILSTheme.GetString("menu_commSave")))// 保存
                    {
                        CommListView.Focus();
                        CommSave();
                    }
                    else if (String.Equals(model.Name, ILSTheme.GetString("menu_commImport")))// 导入
                    {
                        if (ProcessController.GetInstance().StartOrStopTask != null && !ProcessController.GetInstance().StartOrStopTask.IsCompleted)
                        {
                            MessageBox.Show("通信流程关闭或重启中，请等待完成后再操作");
                            return;
                        }
                        string loadpath = Param.scriptPath + "\\CommSettings.xml";
                        if (File.Exists(loadpath))
                        {
                            if (!MessageBox.Show("将覆盖当前通信配置，是否确认导入?", "", MessageBoxButton.OKCancel).Equals(System.Windows.MessageBoxResult.OK))
                            {
                                return;
                            }
                            //string dest = Param.scriptPath + Path.GetFileNameWithoutExtension(loadpath) + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".xml";
                            //File.Move(loadpath, dest);
                        }
                        OpenFileDialog openFileDialog = new OpenFileDialog()
                        {
                            Filter = "XML files (*.xml)|*.xml",
                            Title = ILSTheme.GetString("menu_commImport")
                        };
                        if (openFileDialog.ShowDialog() == true)
                        {
                            File.Copy(openFileDialog.FileName, loadpath, true);
                            UpdateCommInfoList();
                            MessageBox.Show("导入成功");
                        }
                        CommListView.Focus();
                    }
                    else if (String.Equals(model.Name, ILSTheme.GetString("menu_commExport")))// 导出
                    {
                        SaveFileDialog saveFileDialog = new SaveFileDialog
                        {
                            Filter = "XML files (*.xml)|*.xml",
                            Title = ILSTheme.GetString("menu_commExport")
                        };
                        if (saveFileDialog.ShowDialog() == true)
                        {
                            CommListView.Focus();
                            CommSaveOtherPath(saveFileDialog.FileName);
                        }
                    }
                    else if (String.Equals(model.Name, ILSTheme.GetString("CSharpScriptWindowName")))// 脚本
                    {
                        if (ProcessController.GetInstance().StartOrStopTask != null && !ProcessController.GetInstance().StartOrStopTask.IsCompleted)
                        {
                            MessageBox.Show("通信流程关闭或重启中，请等待完成后再操作");
                            return;
                        }
                        CSharpScriptWindow cSharpScriptWindow = new CSharpScriptWindow();
                        cSharpScriptWindow.Closed += (s, e) =>
                        {
                            cSharpScriptWindow.resetRun = null;
                            cSharpScriptWindow = null;
                        };
                        cSharpScriptWindow.resetRun += resetRun;
                        cSharpScriptWindow.ShowDialog();
                    }
                    else if (String.Equals(model.Name, ILSTheme.GetString("menu_comm_template")))
                    {
                        CommTemplateWindow commTemplateWindow = new CommTemplateWindow();
                        commTemplateWindow.TemplateViewModel.ApplyTemplateAction = () =>
                        {
                            UpdateCommInfoList();
                            MessageBox.Show("应用成功");
                        };
                        commTemplateWindow.ShowDialog();
                    }
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        private async void resetRun()
        {
            if (ProcessController.GetInstance().StartOrStopTask != null && !ProcessController.GetInstance().StartOrStopTask.IsCompleted)
            {
                await ProcessController.GetInstance().StartOrStopTask;
            }
            ProcessController.GetInstance().StartOrStopTask = Task.Run(() =>
            {
                if (Param.i_Mode >= 2)
                {
                    ProcessController.GetInstance().Stop();
                    ProcessController.GetInstance().UnInitial();
                    ProcessController.GetInstance().Initial(_viewModel.MainControl);
                    ProcessController.GetInstance().Start();

                    string errorMsg = ProcessController.GetInstance().GetError();
                    if (!String.IsNullOrEmpty(errorMsg))
                    {
                        LogHelper.Event_LogShow("脚本始初化失败, 请参考日志中的错误信息！", true, LogLevel.Error);

                        Param.OnShowMessageBoxCallBack?.Invoke("脚本始初化失败, 请参考日志中的错误信息！");
                    }
                }
            });
        }

        private void CommAdd()
        {
            try
            {
                int max = 0;

                if (_viewModel?.CommViewModel?.CommInfoList.Count > 0)
                {
                    max = _viewModel.CommViewModel.CommInfoList.OrderBy(t => t.TagID).Max(t => t.TagID);
                }

                CommInfoModel commInfoModel = new CommInfoModel()
                {
                    TagID = max + 1,
                    CommType = CommProtocolType.SiemensS7Client.ToString(),
                    InputCommDataList = new ObservableCollection<CommDataModel>(),
                    OutputCommDataList = new ObservableCollection<CommDataModel>(),
                    InputCommTaskList = new ObservableCollection<CommTaskModel>(),
                    OutputCommTaskList = new ObservableCollection<CommTaskModel>()
                };

                _viewModel?.CommViewModel?.CommInfoList.Add(commInfoModel);
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        private bool CheckData()
        {
            try
            {
                return CommStaticMethodForUI.CheckCommInfoData(_viewModel.CommViewModel.CommInfoList);
            }
            catch (Exception ex)
            {
                MessageBox.Show("数据检查失败");
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);

                return false;
            }
        }

        private void CommSave()
        {
            try
            {
                bool ret = CheckData();
                if (!ret)
                {
                    return;
                }

                if (_recordCommViewModel.Equals(_viewModel.CommViewModel))
                {
                    MessageBox.Show("没有需要保存的项");
                    return;
                }
                else
                {
                    if (ProcessController.GetInstance().StartOrStopTask != null && !ProcessController.GetInstance().StartOrStopTask.IsCompleted)
                    {
                        MessageBox.Show("通信流程关闭或重启中，请等待完成后再操作");
                        return;
                    }
                    _viewModel.CommViewModel.SaveCommInfoList();
                    _recordCommViewModel.GetCommInfoList();

                    if (Param.i_Mode >= 2)
                    {
                        ProcessController.GetInstance().Stop();
                        ProcessController.GetInstance().UnInitial();
                        ProcessController.GetInstance().Initial(_viewModel.MainControl);
                        ProcessController.GetInstance().Start();

                        MessageBox.Show("保存成功");
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("保存失败");
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        private void CommSaveOtherPath(string path)
        {
            try
            {
                bool ret = CheckData();
                if (!ret)
                {
                    return;
                }
                else
                {
                    _viewModel.CommViewModel.SaveCommInfoList(path);
                }

                MessageBox.Show("导出成功");
            }
            catch (Exception ex)
            {
                MessageBox.Show("导出失败");
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        private void UpdateCommInfoList()
        {
            _viewModel.CommViewModel.GetCommInfoList();
            _recordCommViewModel.GetCommInfoList();

            if (Param.i_Mode >= 2)
            {
                ProcessController.GetInstance().Stop();
                ProcessController.GetInstance().UnInitial();
                ProcessController.GetInstance().Initial(_viewModel.MainControl);
                ProcessController.GetInstance().Start();
            }
        }


        private void Button_Click_Data_Config(object sender, RoutedEventArgs e)
        {
            this.CommListView.SelectedItem = ((Button)sender).DataContext;
            var CommInfoModel = this.CommListView.SelectedItem as CommInfoModel;

            CommDataAndTaskWindow commManageWindow = new CommDataAndTaskWindow(CommInfoModel);
            commManageWindow.ShowDialog();
        }
        private void Button_Click_Task_Config(object sender, RoutedEventArgs e)
        {
            this.CommListView.SelectedItem = ((Button)sender).DataContext;
            var CommInfoModel = this.CommListView.SelectedItem as CommInfoModel;

            CommTaskManageWindow commManageWindow = new CommTaskManageWindow(CommInfoModel);
            commManageWindow.ShowDialog();
        }

        private void Button_Click_Del(object sender, RoutedEventArgs e)
        {
            try
            {
                this.CommListView.SelectedItem = ((Button)sender).DataContext;
                var commInfoModel = this.CommListView.SelectedItem as CommInfoModel;

                _viewModel.CommViewModel.CommInfoList.Remove(commInfoModel);
                for (int i = 0; i < _viewModel.CommViewModel.CommInfoList.Count(); i++)
                {
                    _viewModel.CommViewModel.CommInfoList[i].TagID = i + 1;
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }
    }

    public class CommTypeToControlForIPConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            var commType = value as string;

            var binding = new Binding("IP") { Mode = BindingMode.TwoWay };

            if (commType == "TcpServer")
            {
                var comboBox = new ComboBox { Width = 150, HorizontalAlignment = HorizontalAlignment.Center };
                foreach (NetworkInterface ni in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (ni.OperationalStatus == OperationalStatus.Up)
                    {
                        foreach (UnicastIPAddressInformation ip in ni.GetIPProperties().UnicastAddresses)
                        {
                            if (ip.Address.AddressFamily == AddressFamily.InterNetwork)
                            {
                                comboBox.Items.Add(ip.Address.ToString());
                            }
                        }
                    }
                }
                comboBox.SetBinding(ComboBox.SelectedItemProperty, binding);
                return comboBox;
            }
            else if (commType == "ModbusRtu")
            {
                var comboBox = new ComboBox { Width = 150, HorizontalAlignment = HorizontalAlignment.Center };
                string[] portNames = System.IO.Ports.SerialPort.GetPortNames();

                if (portNames.Length > 0)
                {
                    foreach (string port in portNames)
                    {
                        comboBox.Items.Add(port.ToString());
                    }
                }
                comboBox.SetBinding(ComboBox.SelectedItemProperty, binding);
                return comboBox;

            }
            else
            {
                // 创建 TextBox 并绑定 Text 到 IP 属性
                var textBox = new TextBox { Width = 150, HorizontalAlignment = HorizontalAlignment.Center };

                // 绑定 TextBox 的 Text 到 IP
                textBox.SetBinding(TextBox.TextProperty, binding);
                return textBox;
            }
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return Binding.DoNothing;
        }
    }

    public class CommTypeToControlForPortConverter : IValueConverter
    {
        private static string[] modbusPortList = new string[] { "9600", "19200", "38400", "57600", "115200" };
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            var commType = value as string;

            var binding = new Binding("Port") { Mode = BindingMode.TwoWay };

            if (commType == "ModbusRtu")
            {
                var comboBox = new ComboBox { Width = 100, HorizontalAlignment = HorizontalAlignment.Center };

                comboBox.ItemsSource = modbusPortList;
                DataTemplate itemTemplate = new DataTemplate();
                FrameworkElementFactory textBlockFactory = new FrameworkElementFactory(typeof(TextBlock));
                textBlockFactory.SetBinding(TextBlock.TextProperty, new System.Windows.Data.Binding("."));
                textBlockFactory.SetValue(TextBlock.FontWeightProperty, FontWeights.Normal);
                itemTemplate.VisualTree = textBlockFactory;

                comboBox.ItemTemplate = itemTemplate;

                comboBox.SetBinding(ComboBox.SelectedItemProperty, binding);
                return comboBox;
            }
            else
            {
                var textBox = new TextBox { Width = 100, HorizontalAlignment = HorizontalAlignment.Center };

                textBox.SetBinding(TextBox.TextProperty, binding);
                return textBox;
            }
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return Binding.DoNothing;
        }
    }



}
