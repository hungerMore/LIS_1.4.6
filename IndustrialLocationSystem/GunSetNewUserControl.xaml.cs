using IndustrialLocationSystem.Model;
using IndustrialLocationSystem.Theme;
using IndustrialLocationSystem.UI.Base;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using System.Timers;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using System.Windows.Threading;

using TsLib; //调用TsLib库，其中log功能不是必须的
using ParamLib; //调用ParamLib库

using CommandManager = IndustrialLocationSystem.UI.Base.CommandManager;

namespace IndustrialLocationSystem
{
    /// <summary>
    /// GunSetNewUserControl.xaml 的交互逻辑
    /// </summary>
    public partial class GunSetNewUserControl : BaseSubView
    {
        private static GunSetNewUserControl m_instance = null;
        private static readonly object locker = new object();
        public static GunSetNewUserControl GetInstance()
        {
            if (m_instance == null)
            {
                lock (locker)
                {
                    m_instance = new GunSetNewUserControl();
                }
            }
            return m_instance;
        }

        GunTest GunTestInfo;  //调用TsLib库

        Menu? _topMenu;
        List<string>? _menuList;

        MainWindowUIViewModel? _viewModel;
        int selectNum = -1;
        //List<GunInstance> GunCommList;


        private DispatcherTimer GunTestTimer;

        ObservableCollection<string> OCMsg;

        public GunSetNewUserControl()
        {
            InitializeComponent();          
        }

        public GunSetNewUserControl(Menu item, MainWindowUIViewModel model)
        {
            InitializeComponent();

            GunTestInfo = new GunTest();  //调用TsLib库
            //GunCommList = new List<GunInstance>();

            this.GunCombobox.ItemsSource = GlobalData.GunTypeList;   //调用TsLib库
            this.comboBox_Mode.ItemsSource = Param.CommuMethodList;  //这里开始调用ParamLib库
            this.menu_Gun_baudrate_ComboBox.ItemsSource = Param.BaudRateList;//波特率
            this.menu_Gun_open_ComboBox.ItemsSource = Param.DOList;
            this.menu_Gun_close_ComboBox.ItemsSource = Param.DOList;
            this.menu_Gun_open_value_ComboBox.ItemsSource = Param.DOValueList;
            this.menu_Gun_close_value_ComboBox.ItemsSource = Param.DOValueList;
            this.menu_Gun_OKMessage_ComboBox.ItemsSource = Param.IOList;
            this.menu_Gun_OKMessage_value_ComboBox.ItemsSource = Param.IOValueList;
            this.menu_Gun_NGMessage_ComboBox.ItemsSource = Param.IOList;
            this.menu_Gun_NGMessage_value_ComboBox.ItemsSource = Param.IOValueList;
            this.menu_Gun_serial_ComboBox.ItemsSource = Param.SerialPortList;//串口号

            _topMenu = item;
            _viewModel = model;

            this.Loaded += GunSetNewUserControl_Loaded;
            this.Unloaded += GunSetNewUserControl_Unloaded;

            OCMsg = new ObservableCollection<string>();

            selectNum = 0;

            //Init();

            InitGunTestTimer();//电枪timer初始化

        }

        private void GunSetNewUserControl_Unloaded(object sender, RoutedEventArgs e)
        {

            if (_topMenu != null)
            {
                _topMenu.ItemsSource = null;
                _topMenu.CommandBindings.Clear();

                if (GunTestTimer != null)
                {
                    GunTestTimer.Stop();

                    // GunTestTimer.Close();
                    //GunTestTimer.Dispose();
                }
            }
            for (int i = 0; i < Param.GunList.Count; i++)
            {
                Param.GunCommList[i].SetControlFlag(!Param.NoControlGun);
            }
        }

        private void GunSetNewUserControl_Loaded(object sender, RoutedEventArgs e)
        {
            _topMenu?.Items?.Clear();

            if (_topMenu != null)
            {
                _topMenu.ItemsSource = _viewModel?.GunTestViewModel.MenuListViewModel;

                // _editMenuItem = _topMenu.ItemContainerGenerator.ContainerFromIndex(_topMenu.Items.Count - 1) as MenuItem;
                _topMenu.CommandBindings.Add(new CommandBinding(CommandManager.Menu_ItemOnSelectedCommand, OnClicMenuItemHandler));

                //重新加载默认选中第一个电枪
                if (Param.GunNum > 0) //调用ParamLib库
                {
                    Init();

                    GunIDCombobox_SelectionChanged(null, null);
                }



                //GunTestTimer.Start();
            }

            _viewModel.MainControl.InitGunTest();

            EnableMenuItemByIndex(1, false);//初始页面禁用启动使能
            EnableMenuItemByIndex(2, false);//初始页面禁用更新Pset
            EnableMenuItemByIndex(3, false);//初始页面禁用切换Pset

            menu_Gun_torque_TextBox.Background = Brushes.White;
            menu_Gun_torque_TextBox.Text = "";
            menu_Gun_angle_TextBox.Background = Brushes.White;
            menu_Gun_angle_TextBox.Text = "";
            menu_Gun_result_TextBox.Background = Brushes.White;
            menu_Gun_result_TextBox.Text = "";
            SetMenuName(1, ILSTheme.GetString("menu_Open"));
            for(int i=0;i< Param.publicData.list_GunResult.Count; i++)
            {
                Param.publicData.list_GunResult[i].b_Result = false;
            }

            for (int i = 0; i < Param.GunList.Count; i++)
            {
                Param.GunCommList[i].SetControlFlag(true);
            }
            GunIDCombobox.IsEnabled = true;
        }


        private void EnableMenuItemByIndex(int index, bool isEnable)
        {
            if (_topMenu != null && index > -1)
            {
                var menu = _topMenu.ItemContainerGenerator.ContainerFromIndex(index) as MenuItem;
                if (menu != null && _viewModel != null)
                {
                    Dispatcher.Invoke(() =>
                    {
                        menu.IsEnabled = isEnable;
                    });
                }
            }
        }

        private void InitGunTestTimer()
        {
            try
            {
                //int interval = 1000;
                //GunTestTimer = new Timer() { AutoReset = true, Enabled = true, Interval = interval };
                //GunTestTimer.Elapsed += GunTestTimer_Elapsed;

                GunTestTimer = new DispatcherTimer();
                GunTestTimer.Interval = new TimeSpan(0, 0, 1);
                GunTestTimer.Tick += GunTestTimer_Tick;

            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);  //调用TsLib库
            }

        }

        private void GunTestTimer_Tick(object? sender, EventArgs e)
        {
            try
            {
                //LogHelper.Event_LogShow("------电枪连接----", true);

                if (Param.GunList[selectNum].b_Com) //调用ParamLib库
                {
                    if (Param.publicData.list_GunResult.Count > 0 && Param.publicData.list_GunResult[selectNum].b_Result) //调用ParamLib库
                    {
                        if (Param.publicData.list_GunResult[selectNum].str_Result == "OK") //调用ParamLib库
                        {
                            //menu_Gun_OKMessage_TextBlock.Text = "OK";
                            //menu_Gun_OKMessage_Border.Background = Brushes.Green;

                            menu_Gun_OKMessage_TextBox.Text = "OK";
                            menu_Gun_OKMessage_TextBox.Background = Brushes.Green;
                        }
                        else if (Param.publicData.list_GunResult[selectNum].str_Result == "NG") //调用ParamLib库
                        {
                            //menu_Gun_NGMessage_TextBlock.Text = "NG";
                            //menu_Gun_NGMessage_Border.Background = Brushes.Red;

                            menu_Gun_NGMessage_TextBox.Text = "NG";
                            menu_Gun_NGMessage_TextBox.Background = Brushes.Red;
                        }
                        else
                        {
                            //menu_Gun_OKMessage_TextBlock.Text = "Wait";
                            //menu_Gun_OKMessage_Border.Background = Brushes.WhiteSmoke;

                            menu_Gun_OKMessage_TextBox.Text = "Wait";
                            menu_Gun_OKMessage_TextBox.Background = Brushes.WhiteSmoke;

                            //menu_Gun_NGMessage_TextBlock.Text = "Wait";
                            //menu_Gun_NGMessage_Border.Background = Brushes.WhiteSmoke;

                            menu_Gun_NGMessage_TextBox.Text = "Wait";
                            menu_Gun_NGMessage_TextBox.Background = Brushes.WhiteSmoke;
                        }
                    }
                    else
                    {
                        //menu_Gun_OKMessage_TextBlock.Text = "Wait";
                        //menu_Gun_OKMessage_Border.Background = Brushes.WhiteSmoke;

                        menu_Gun_OKMessage_TextBox.Text = "Wait";
                        menu_Gun_OKMessage_TextBox.Background = Brushes.WhiteSmoke;

                        //menu_Gun_NGMessage_TextBlock.Text = "Wait";
                        //menu_Gun_NGMessage_Border.Background = Brushes.WhiteSmoke;

                        menu_Gun_NGMessage_TextBox.Text = "Wait";
                        menu_Gun_NGMessage_TextBox.Background = Brushes.WhiteSmoke;
                    }
                }
                else
                {
                    if (Param.publicData.list_GunResult.Count > 0 && Param.publicData.list_GunResult[selectNum].b_Result) //调用ParamLib库
                    {
                        menu_Gun_angle_TextBox.Background = Brushes.White;
                        menu_Gun_angle_TextBox.Text = Param.publicData.list_GunResult[selectNum].d_angle.ToString("f3"); //调用ParamLib库
                        //menu_Gun_angle_Border.Background = Brushes.White;
                        //menu_Gun_angle_TextBlock.Text = Param.publicData.list_GunResult[selectNum].d_angle.ToString("f3");

                        //menu_Gun_torque_Border.Background = Brushes.White;
                        //menu_Gun_torque_TextBlock.Text = Param.publicData.list_GunResult[selectNum].d_toruqe.ToString("f3");
                        menu_Gun_torque_TextBox.Background = Brushes.White;
                        menu_Gun_torque_TextBox.Text = Param.publicData.list_GunResult[selectNum].d_toruqe.ToString("f3"); //调用ParamLib库



                        if (Param.publicData.list_GunResult[selectNum].str_Result == "OK") //调用ParamLib库
                        {
                            menu_Gun_result_TextBox.Background = Brushes.Green;
                            menu_Gun_result_TextBox.Text = Param.publicData.list_GunResult[selectNum].str_Result; //调用ParamLib库
                            //menu_Gun_result_Border.Background = Brushes.Green;
                            //menu_Gun_result_TextBlock.Text = Param.publicData.list_GunResult[selectNum].str_Result;
                        }
                        else if (Param.publicData.list_GunResult[selectNum].str_Result == "NG") //调用ParamLib库
                        {
                            menu_Gun_result_TextBox.Background = Brushes.Red;
                            menu_Gun_result_TextBox.Text = Param.publicData.list_GunResult[selectNum].str_Result; //调用ParamLib库

                            //menu_Gun_result_Border.Background = Brushes.Red;
                            //menu_Gun_result_TextBlock.Text = Param.publicData.list_GunResult[selectNum].str_Result;
                        }
                        else
                        {
                            menu_Gun_result_TextBox.Background = Brushes.WhiteSmoke;
                            menu_Gun_result_TextBox.Text = "Wait";
                            //menu_Gun_result_Border.Background = Brushes.WhiteSmoke;
                            //menu_Gun_result_TextBlock.Text = "Wait";
                        }
                    }
                    else
                    {
                        //menu_Gun_angle_Border.Background = Brushes.White;
                        //menu_Gun_angle_TextBlock.Text = "Wait";

                        menu_Gun_angle_TextBox.Background = Brushes.White;
                        menu_Gun_angle_TextBox.Text = "Wait";

                        //menu_Gun_torque_Border.Background = Brushes.White;
                        //menu_Gun_torque_TextBlock.Text = "Wait";
                        menu_Gun_torque_TextBox.Background = Brushes.White;
                        menu_Gun_torque_TextBox.Text = "Wait";

                        //menu_Gun_result_Border.Background = Brushes.Green;
                        //menu_Gun_result_TextBlock.Text = "Wait";
                        menu_Gun_result_TextBox.Background = Brushes.Green;
                        menu_Gun_result_TextBox.Text = "Wait";
                    }
                    if (Param.publicData.Rev_Msg.Count > 0) //调用ParamLib库
                    {
                        FlowDocument mcFlowDoc = new FlowDocument();
                        Paragraph para = new Paragraph();

                        for (int i = 0; i < Param.publicData.Rev_Msg.Count; i++) //调用ParamLib库
                        {
                            // ShowRXMsg(richTextBox_Msg, Param.publicData.Rev_Msg[i]);
                            para.Inlines.Add(new Run(Param.publicData.Rev_Msg[i])); //调用ParamLib库
                            mcFlowDoc.Blocks.Add(para);

                            this.menu_Gun_receiveMessage_RichTextBox.AppendText(Param.publicData.Rev_Msg[i]); //调用ParamLib库
                            Param.publicData.Rev_Msg.RemoveAt(i); //调用ParamLib库
                        }

                        //menu_Gun_receiveMessage_RichTextBox.Document = mcFlowDoc;
                    }

                    if (Param.publicData.Send_Msg.Count > 0) //调用ParamLib库
                    {

                        FlowDocument mcFlowDoc = new FlowDocument();
                        Paragraph para = new Paragraph();
                        for (int i = 0; i < Param.publicData.Send_Msg.Count; i++) //调用ParamLib库
                        {
                            // ShowRXMsg(richTextBox_Send, Param.publicData.Send_Msg[i]);

                            para.Inlines.Add(new Run(Param.publicData.Send_Msg[i])); //调用ParamLib库
                            mcFlowDoc.Blocks.Add(para);


                            this.menu_Gun_sendMessage_RichTextBox.AppendText(Param.publicData.Send_Msg[i]); //调用ParamLib库
                            Param.publicData.Send_Msg.RemoveAt(i); //调用ParamLib库
                        }

                        // this.menu_Gun_sendMessage_RichTextBox.Dispatcher.Invoke(new Action(delegate { menu_Gun_sendMessage_RichTextBox.Text = (j++).ToString(); }));
                    }

                    if (Param.publicData.Err_Msg.Count > 0) //调用ParamLib库
                    {
                        FlowDocument mcFlowDoc = new FlowDocument();
                        Paragraph para = new Paragraph();
                        for (int i = 0; i < Param.publicData.Err_Msg.Count; i++) //调用ParamLib库
                        {
                            //ShowRXMsg(richTextBox_Msg, Param.publicData.Err_Msg[i]);
                            para.Inlines.Add(new Run(Param.publicData.Err_Msg[i])); //调用ParamLib库
                            mcFlowDoc.Blocks.Add(para);

                            this.menu_Gun_receiveMessage_RichTextBox.AppendText(Param.publicData.Err_Msg[i]); //调用ParamLib库
                            Param.publicData.Err_Msg.RemoveAt(i); //调用ParamLib库
                        }
                        //this.Dispatcher.Invoke(new Action(delegate
                        //{
                        //    menu_Gun_receiveMessage_RichTextBox.Document = mcFlowDoc;
                        //}));
                    }

                    //if (commu.pset_num != 0)
                    //{
                    //    if (commu.pset_num != i_Pset)
                    //    {
                    //        i_Pset = commu.pset_num;
                    //        if (i_Pset != 0)
                    //        {
                    //            comboBox_Prom.Items.Clear();
                    //            for (int i = 0; i < i_Pset; i++)
                    //            {
                    //                comboBox_Prom.Items.Add((i + 1).ToString());
                    //            }
                    //            ini.IniWriteValue("Gun" + selectNum.ToString(), "P_Set", i_Pset.ToString());
                    //        }
                    //    }
                    //}
                }
            }
            catch (Exception ex)
            {
                try
                {

                    GunTestTimer.Stop();
                    // GunTestTimer.Close();
                    //GunTestTimer.Dispose();

                    LogHelper.Event_LogShow("------电枪反馈结果信号报错：" + ex.ToString() + "------", true); //调用TsLib库
                }
                catch (Exception ex1)
                {
                    LogHelper.Event_LogShow(ex1.ToString(), LogLevel.Error); //调用TsLib库
                }
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error); //调用TsLib库

            }
        }

        private void Init()
        {
            try
            {
                LogHelper.Event_LogShow("--------触发电枪界面：", true); //调用TsLib库
                //tabControl1.SelectedIndex = 3;
                Stopwatch st = new Stopwatch();
                st.Start();
                //timer1.Enabled = true;
                //b_Write = false;
                this.GunIDCombobox.Items.Clear();

                if (Param.GunNum > 0) //调用ParamLib库
                {
                    //GunCommList.Clear();
                    for (int i = 0; i < Param.GunNum; i++) //调用ParamLib库
                    {
                        this.GunIDCombobox.Items.Add((Param.GunList[i].GunID+1).ToString()); //调用ParamLib库

                        //GunCommList.Add(new GunInstance(Param.GunList[i]));
                    }
                }             

                if (Param.GunNum <= selectNum) //调用ParamLib库
                {
                    selectNum = 0;
                }

                this.GunIDCombobox.SelectedIndex = selectNum;
                //timer2.Enabled = false;
                //i_TabNum = 3;
                LogHelper.Event_LogShow("   已切换电枪界面    ", true); //调用TsLib库
                st.Stop();
                LogHelper.Event_LogShow("电枪界面参数更新：" + st.ElapsedMilliseconds.ToString() + "ms"); //调用TsLib库
                //b_Write = true;
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error); //调用TsLib库
            }
        }

        private void OnClicMenuItemHandler(object sender, ExecutedRoutedEventArgs executedRoutedEventArgs)
        {
            try
            {
                if (executedRoutedEventArgs.Parameter is MenuItemViewModel model && _viewModel != null && _viewModel.MainControl != null)
                {
                    if (String.Equals(model.Name, ILSTheme.GetString("menu_StartConnect")) || String.Equals(model.Name, ILSTheme.GetString("menu_CloseConnect")))//启动连接 断开连接
                    {
                        button_Tsp_Click(model.Name);
                    }
                    else if (String.Equals(model.Name, ILSTheme.GetString("menu_Open")))// 打开使能
                    {
                        EnableClick();
                    }
                    else if (String.Equals(model.Name, ILSTheme.GetString("menu_Close")))//关闭使能
                    {
                        DisableClick();
                    }
                    else if (String.Equals(model.Name, ILSTheme.GetString("menu_Open_Serial_Connect")) || String.Equals(model.Name, ILSTheme.GetString("menu_Close_Serical_Connect")))//打开串口 关闭串口
                    {
                        ComClick(model.Name);
                    }
                    else if (String.Equals(model.Name, ILSTheme.GetString("menu_SwitchPset")))//切换程序
                    {
                        SwitchPset();
                    }
                    else if (String.Equals(model.Name, ILSTheme.GetString("menu_UpdatePset")))//更新Pset
                    {
                        UpdatePset();
                    }
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error); //调用TsLib库
            }
        }

        //更新Pset
        private void UpdatePset()
        {
            try
            {
                //if (1 == comboBox_Mode.SelectedIndex)
                //{
                //   Param.GunCommList[selectNum].SetPset(menu_Gun_projID_Combox_2.SelectedValue.ToString());
                //}
                //else if (0 == comboBox_Mode.SelectedIndex)
                //{
                //    Param.GunCommList[selectNum].SetPset(menu_Gun_projID_ComboBox.SelectedValue.ToString());
                //}

                Dispatcher.Invoke(new Action(() =>
                {
                    menu_Gun_projID_ComboBox.ItemsSource = Param.GetPsetListByID(GunIDCombobox.SelectedIndex);
                }));
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error); //调用TsLib库
            }
        }

        //切换程序
        private void SwitchPset()
        {
            try
            {
                //if (1 == comboBox_Mode.SelectedIndex)
                //{
                //   Param.GunCommList[selectNum].SetPset(menu_Gun_projID_Combox_2.SelectedValue.ToString());
                //}
                //else if (0 == comboBox_Mode.SelectedIndex)
                //{
                //    Param.GunCommList[selectNum].SetPset(menu_Gun_projID_ComboBox.SelectedValue.ToString());
                //}

                Param.GunCommList[selectNum].SetPset(menu_Gun_projID_ComboBox.SelectedValue.ToString()); //调用ParamLib库
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error); //调用TsLib库
            }
        }

        private void DisableClick()
        {
            try
            {
                Param.GunCommList[selectNum].Disable(); //调用ParamLib库
                LogHelper.Event_LogShow("电枪界面：关闭电枪使能", true); //调用TsLib库
                SetMenuName(1, ILSTheme.GetString("menu_Open"));
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error); //调用TsLib库
            }
        }

        /// <summary>
        /// 打开使能
        /// </summary>
        private void EnableClick()
        {
            try
            {
                Param.GunCommList[selectNum].Enable(); //调用ParamLib库
                LogHelper.Event_LogShow("电枪界面：打开电枪使能", true); //调用TsLib库

                SetMenuName(1, ILSTheme.GetString("menu_Close"));
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error); //调用TsLib库
            }
        }


        private void ComClick(string name)
        {
            try
            {
                if (name.Equals(ILSTheme.GetString("menu_Open_Serial_Connect")))//"打开串口"
                {
                    if (Param.GunList[selectNum].Str_Com != null && Param.GunList[selectNum].Str_Baud != null) //调用ParamLib库
                    {
                        Param.GunCommList[selectNum].Open(Param.OutputGunLog); //调用ParamLib库
                        Param.publicData.list_GunResult[selectNum].b_StartWork = true; //调用ParamLib库

                        SetMenuName(ILSTheme.GetString("menu_Close_Serical_Connect") ?? "关闭串口");
                        GunIDCombobox.IsEnabled = false;
                    }
                    else
                    {
                        MessageBox.Show("串口号和波特率未设置，请检查后再进行连接");
                    }

                    EnableMenuItemByIndex(1, true);
                    //EnableMenuItemByIndex(2, true);
                }
                else if (name.Equals(ILSTheme.GetString("menu_Close_Serical_Connect")))//"关闭串口"
                {
                    Param.GunCommList[selectNum].Close(); //调用ParamLib库
                    Param.publicData.list_GunResult[selectNum].b_StartWork = false; //调用ParamLib库

                    SetMenuName(ILSTheme.GetString("menu_Open_Serial_Connect") ?? "打开串口");

                    EnableMenuItemByIndex(1, false);
                    //EnableMenuItemByIndex(2, false);

                    GunIDCombobox.IsEnabled = true;
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error); //调用TsLib库
            }

        }


        private void button_Tsp_Click(string name)
        {
            try
            {
                if (name.Equals(ILSTheme.GetString("menu_StartConnect")))//启动连接
                {
                    GunTestInfo.Gun_Commu.P_Set = Param.GunList[selectNum].P_Set; //调用ParamLib库
                    
                    Task.Run(() =>
                    {
                        SetMenuName(ILSTheme.GetString("menu_connecting"));
                        Param.GunCommList[selectNum].Open(Param.OutputGunLog);//启动连接 //调用ParamLib库
                        if (!Param.GunCommList[selectNum].GetStatus()) //调用ParamLib库
                        {
                            MessageBox.Show("电枪连接出错");
                            Param.publicData.Err_Msg.Clear(); //调用ParamLib库
                            SetMenuName(ILSTheme.GetString("menu_StartConnect"));
                        }
                        else
                        {
                            SetMenuName(ILSTheme.GetString("menu_CloseConnect"));
                            Param.publicData.list_GunResult[selectNum].b_Rev = true; //调用ParamLib库
                            Param.publicData.list_GunResult[selectNum].b_StartWork = true; //调用ParamLib库
                                                                                           //timer2.Enabled = true;
                            LogHelper.Event_LogShow("电枪界面：已打开电枪连接"); //调用TsLib库


                            if (GunTestTimer != null)
                            {
                                GunTestTimer.Start();
                            }

                            EnableMenuItemByIndex(1, true);//打开使能按钮可用
                            EnableMenuItemByIndex(2, true);//更新Pset按钮可用
                            EnableMenuItemByIndex(3, true);//切换Pset按钮可用

                            Dispatcher.Invoke(new Action(() => { GunIDCombobox.IsEnabled = false; }));
                        }
                    });
                    
                }
                else if (name.Equals(ILSTheme.GetString("menu_CloseConnect")))//断开连接
                {
                    SetMenuName(ILSTheme.GetString("menu_StartConnect"));

                    if (GunTestTimer != null)
                    {
                        GunTestTimer.Stop();
                    }

                    Param.GunCommList[selectNum].Close();//断开连接 //调用ParamLib库

                    Param.publicData.list_GunResult[selectNum].b_Rev = false; //调用ParamLib库
                    Param.publicData.list_GunResult[selectNum].b_StartWork = false; //调用ParamLib库
                    //timer2.Enabled = false;
                    LogHelper.Event_LogShow("电枪界面：已关闭电枪连接"); //调用TsLib库

                    SetMenuName(1, ILSTheme.GetString("menu_Open"));
                    EnableMenuItemByIndex(1, false);
                    EnableMenuItemByIndex(2, false);
                    EnableMenuItemByIndex(3, false);
                    GunIDCombobox.IsEnabled = true;
                    menu_Gun_torque_TextBox.Background = Brushes.White;
                    menu_Gun_torque_TextBox.Text = "";
                    menu_Gun_angle_TextBox.Background = Brushes.White;
                    menu_Gun_angle_TextBox.Text = "";
                    menu_Gun_result_TextBox.Background = Brushes.White;
                    menu_Gun_result_TextBox.Text = "";
                    for (int i = 0; i < Param.publicData.list_GunResult.Count; i++)
                    {
                        Param.publicData.list_GunResult[i].b_Result = false;
                    }
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error); //调用TsLib库
            }
        }
        private void SetMenuName(int i, string name)
        {
            try
            {
                _viewModel?.GunTestViewModel?.SetName(i, name);
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error); //调用TsLib库
            }
        }

        private void SetMenuName(string name)
        {
            SetMenuName(0, name);
        }

        private void comboBox_Mode_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            try
            {
                if (comboBox_Mode.SelectedItem != null)
                {
                    GunTestInfo.Gun_Commu.Mode = comboBox_Mode.SelectedItem.ToString().Trim();

                    if (comboBox_Mode.SelectedIndex == 1)
                    {
                        this.net_lan.Visibility = Visibility.Hidden;
                        this.com_io.Visibility = Visibility.Visible;

                        this.menu_Gun_projID_Combox_2.ItemsSource = Param.GetPsetListByID(selectNum);

                        if (Param.GunList[selectNum].Str_Com != null)
                        {
                            int iCom = menu_Gun_serial_ComboBox.Items.IndexOf(Param.GunList[selectNum].Str_Com);
                            if (iCom >= 0)
                            {
                                menu_Gun_serial_ComboBox.SelectedIndex = iCom;
                            }
                        }

                        if (Param.GunList[selectNum].Str_Baud != null)
                        {
                            int iBaud = menu_Gun_baudrate_ComboBox.Items.IndexOf(Param.GunList[selectNum].Str_Baud);
                            if (iBaud >= 0)
                            {
                                menu_Gun_baudrate_ComboBox.SelectedIndex = iBaud;
                            }
                        }

                        menu_Gun_open_ComboBox.SelectedIndex = Param.publicData.i_enable; 
                        int ib = menu_Gun_open_value_ComboBox.Items.IndexOf(Convert.ToBoolean(Param.publicData.b_enable)); //调用ParamLib库
                        if (ib >= 0)
                        {
                            menu_Gun_open_value_ComboBox.SelectedIndex = ib;
                        }

                        menu_Gun_close_ComboBox.SelectedIndex = Param.publicData.i_unable;
                        int ibu = menu_Gun_close_value_ComboBox.Items.IndexOf(Param.publicData.b_unable); //调用ParamLib库

                        if (ibu >= 0)
                        {
                            menu_Gun_close_value_ComboBox.SelectedIndex = ibu;
                        }


                        menu_Gun_OKMessage_ComboBox.SelectedIndex = Param.publicData.i_OK;
                        int iOK = menu_Gun_OKMessage_value_ComboBox.Items.IndexOf(Convert.ToBoolean(Param.publicData.b_OK));
                        if (iOK >= 0)
                        {
                            menu_Gun_OKMessage_value_ComboBox.SelectedIndex = iOK;
                        }

                        menu_Gun_NGMessage_ComboBox.SelectedIndex = Param.publicData.i_NG;
                        int iNG = this.menu_Gun_NGMessage_value_ComboBox.Items.IndexOf(Convert.ToBoolean(Param.publicData.b_NG));
                        if (iNG >= 0)
                        {
                            menu_Gun_NGMessage_value_ComboBox.SelectedIndex = iNG;
                        }

                        GunTestInfo.Gun_Commu.b_Com = true;
                        menu_Gun_projID_Combox_2.SelectedValue = Param.GunList[selectNum].P_Set.ToString(); 
                    }
                    else if (comboBox_Mode.SelectedIndex == 0)
                    {
                        this.net_lan.Visibility = Visibility.Visible;
                        this.com_io.Visibility = Visibility.Hidden;
            
                        this.menu_Gun_projID_ComboBox.ItemsSource = Param.GetPsetListByID(selectNum);

                        GunTestInfo.Gun_Commu.b_Com = false;

                        menu_Gun_IP_TextBox.Text = Param.GunList[selectNum].Str_IP;
                        menu_Gun_gunport_TextBox.Text = Param.GunList[selectNum].Port.ToString();

                        menu_Gun_projID_ComboBox.SelectedValue = Param.GunList[selectNum].P_Set.ToString();
                        //menu_Gun_projID_ComboBox.IsEnabled = false;
                    }
                    else
                    {
                        this.net_lan.Visibility = Visibility.Hidden;
                        this.com_io.Visibility = Visibility.Hidden;

                        GunTestInfo.Gun_Commu.b_Com = false;
                    }
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error); //调用TsLib库
            }
        }

        private void GunIDCombobox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            try
            {
                if (this.GunIDCombobox.SelectedItem != null)
                {
                    selectNum = this.GunIDCombobox.SelectedIndex;

                    if (Param.GunList.Count > selectNum)
                    {
                        for (int num = 0; num < Param.GunCommList.Count; num++)
                        {
                            Param.GunCommList[num].Close();
                        }

                        this.GunCombobox.Text = null;
                        int i = GunCombobox.Items.IndexOf(Param.GunList[selectNum].Type);
                        if (i >= 0)
                        {
                            this.GunCombobox.SelectedIndex = i;
                        }

                        comboBox_Mode.Text = null;
                        int n = comboBox_Mode.Items.IndexOf(Param.GunList[selectNum].Mode);
                        if (n >= 0)
                        {
                            comboBox_Mode.SelectedIndex = n;

                            //根据通讯方式判断
                            if (0 == n)//网口
                            {
                                SetMenuName(ILSTheme.GetString("menu_StartConnect") ?? "启动连接");
                                SetMenuName(1, ILSTheme.GetString("menu_Open") ?? "打开使能");
                                EnableMenuItemByIndex(0, true);
                                EnableMenuItemByIndex(1, false);
                            }
                            else if (1 == n)//串口
                            {
                                SetMenuName(0, ILSTheme.GetString("menu_Open_Serial_Connect") ?? "打开串口");
                                SetMenuName(1, ILSTheme.GetString("menu_Open") ?? "打开使能");
                                EnableMenuItemByIndex(0, true);
                                EnableMenuItemByIndex(1, false);
                            }
                        }

                        //停止timer
                        if (GunTestTimer != null)
                        {
                            GunTestTimer.Stop();
                        }

                        //启动定时器
                        //if (!GunTestTimer.IsEnabled)
                        //{
                        //    GunTestTimer.Start();
                        //}

                        this.menu_Gun_receiveMessage_RichTextBox.Document.Blocks.Clear();
                        menu_Gun_sendMessage_RichTextBox.Document.Blocks.Clear();
                    }
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error); //调用TsLib库
            }
        }

        private void GunCombobox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            try
            {
                if (GunCombobox.SelectedItem != null)
                {
                    //if (b_Write)
                    //{
                    //    ini.IniWriteValue("Gun" + selectNum.ToString(), "Gun", comboBox_Gun.SelectedItem.ToString());
                    //}

                    string selectItem = GlobalData.GunTypeList[GunCombobox.SelectedIndex]; //调用TsLib库

                    //Param.ModifyListAdd("Gun" + selectNum.ToString(), "Gun", selectItem);
                    Param.IniWrite("Gun" + selectNum.ToString(), "Gun", selectItem); //调用ParamLib库
                    var gun = Param.GunList[selectNum]; //调用ParamLib库
                    gun.Type = selectItem;
                    Param.GunList[selectNum] = gun; //调用ParamLib库

                    GunTestInfo.Gun_Commu.Type = selectItem;
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error); //调用TsLib库
            }
        }

        //电枪IP
        private void menu_Gun_IP_TextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            try
            {
                if (menu_Gun_IP_TextBox.Text != "")
                {
                    Param.IniWrite("Gun" + selectNum.ToString(), "IP", menu_Gun_IP_TextBox.Text); //调用ParamLib库
                    var gun = Param.GunList[selectNum]; //调用ParamLib库
                    gun.Str_IP = menu_Gun_IP_TextBox.Text;
                    Param.GunList[selectNum] = gun; //调用ParamLib库

                    GunTestInfo.Gun_Commu.Str_IP = menu_Gun_IP_TextBox.Text;
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error); //调用TsLib库
            }
        }

        //电枪PORT
        private void menu_Gun_gunport_TextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            try
            {
                if (menu_Gun_gunport_TextBox.Text != "")
                {
                    Param.IniWrite("Gun" + selectNum.ToString(), "Port", menu_Gun_gunport_TextBox.Text); //调用ParamLib库

                    var gun = Param.GunList[selectNum]; //调用ParamLib库
                    gun.Port = Convert.ToInt32(menu_Gun_gunport_TextBox.Text);
                    Param.GunList[selectNum] = gun; //调用ParamLib库

                    GunTestInfo.Gun_Commu.Port = Convert.ToInt32(menu_Gun_gunport_TextBox.Text);
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error); //调用TsLib库
            }
        }

        private void menu_Gun_receiveMessage_RichTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            try
            {
                menu_Gun_receiveMessage_RichTextBox.ScrollToEnd();
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error); //调用TsLib库
            }
        }

        private void menu_Gun_sendMessage_RichTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            try
            {
                menu_Gun_sendMessage_RichTextBox.ScrollToEnd();
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error); //调用TsLib库
            }
        }

        //串口号
        private void menu_Gun_serial_ComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            try
            {
                if (menu_Gun_serial_ComboBox.SelectedItem != null)
                {
                    Param.IniWrite("Gun" + selectNum.ToString(), "Com ", menu_Gun_serial_ComboBox.SelectedItem.ToString().Trim()); //调用ParamLib库

                    var gun = Param.GunList[selectNum]; //调用ParamLib库
                    gun.Str_Com = menu_Gun_serial_ComboBox.SelectedItem.ToString().Trim();
                    Param.GunList[selectNum] = gun; //调用ParamLib库
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error); //调用TsLib库
            }
        }

        //波特率
        private void menu_Gun_baudrate_ComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            try
            {
                if (menu_Gun_baudrate_ComboBox.SelectedItem != null)
                {
                    Param.IniWrite("Gun" + selectNum.ToString(), "Baud ", menu_Gun_baudrate_ComboBox.SelectedItem.ToString().Trim()); //调用ParamLib库

                    var gun = Param.GunList[selectNum]; //调用ParamLib库
                    gun.Str_Baud = menu_Gun_baudrate_ComboBox.SelectedItem.ToString().Trim();
                    Param.GunList[selectNum] = gun; //调用ParamLib库
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error); //调用TsLib库
            }
        }

        //打开使能 端口
        private void menu_Gun_open_ComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            try
            {
                if (menu_Gun_open_ComboBox.SelectedItem != null)
                {
                    Param.publicData.i_enable = menu_Gun_open_ComboBox.SelectedIndex; //调用ParamLib库
                    Param.IniWrite("IO", "enable", Param.publicData.i_enable.ToString()); //调用ParamLib库
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error); //调用TsLib库
            }
        }

        //打开使能 值
        private void menu_Gun_open_value_ComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            try
            {
                if (menu_Gun_open_value_ComboBox.SelectedItem != null)
                {
                    Param.publicData.b_enable = Convert.ToBoolean(menu_Gun_open_value_ComboBox.SelectedItem.ToString().Trim()); //调用ParamLib库
                    Param.IniWrite("IO", "enableValue", Param.publicData.b_enable.ToString()); //调用ParamLib库
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error); //调用TsLib库
            }
        }

        //关闭使能 端口
        private void menu_Gun_close_ComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            try
            {
                if (menu_Gun_close_ComboBox.SelectedItem != null)
                {
                    Param.publicData.i_unable = menu_Gun_close_ComboBox.SelectedIndex; //调用ParamLib库
                    Param.IniWrite("IO", "unable", Param.publicData.i_unable.ToString()); //调用ParamLib库
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error); //调用TsLib库
            }

        }

        //关闭使能 值
        private void menu_Gun_close_value_ComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            try
            {
                if (menu_Gun_close_value_ComboBox.SelectedItem != null)
                {
                    Param.publicData.b_unable = Convert.ToBoolean(menu_Gun_close_value_ComboBox.SelectedItem.ToString().Trim()); //调用ParamLib库
                    Param.IniWrite("IO", "unableValue", Param.publicData.b_unable.ToString()); //调用ParamLib库
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error); //调用TsLib库
            }
        }

        //OK信号 端口
        private void menu_Gun_OKMessage_ComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            try
            {
                if (menu_Gun_OKMessage_ComboBox.SelectedItem != null)
                {
                    Param.publicData.i_OK = menu_Gun_OKMessage_ComboBox.SelectedIndex; //调用ParamLib库
                    Param.IniWrite("IO", "OK", Param.publicData.i_OK.ToString()); //调用ParamLib库
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error); //调用TsLib库
            }
        }

        //OK信号 值
        private void menu_Gun_OKMessage_value_ComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            try
            {
                if (menu_Gun_OKMessage_value_ComboBox.SelectedItem != null)
                {
                    Param.publicData.b_OK = Convert.ToBoolean(menu_Gun_OKMessage_value_ComboBox.SelectedItem.ToString().Trim()); //调用ParamLib库
                    Param.IniWrite("IO", "OKValue", Param.publicData.b_OK.ToString()); //调用ParamLib库
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error); //调用TsLib库
            }
        }

        //NG信号 端口
        private void menu_Gun_NGMessage_ComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            try
            {
                if (menu_Gun_NGMessage_ComboBox.SelectedItem != null)
                {
                    Param.publicData.i_NG = menu_Gun_NGMessage_ComboBox.SelectedIndex; //调用ParamLib库
                    Param.IniWrite("IO", "NG", Param.publicData.i_NG.ToString()); //调用ParamLib库
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error); //调用TsLib库
            }
        }

        //NG信号 值
        private void menu_Gun_NGMessage_value_ComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            try
            {
                if (menu_Gun_NGMessage_value_ComboBox.SelectedItem != null)
                {
                    Param.publicData.b_NG = Convert.ToBoolean(menu_Gun_NGMessage_value_ComboBox.SelectedItem.ToString().Trim()); //调用ParamLib库
                    Param.IniWrite("IO", "NGValue", Param.publicData.b_NG.ToString()); //调用ParamLib库
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error); //调用TsLib库
            }
        }
    }

}
