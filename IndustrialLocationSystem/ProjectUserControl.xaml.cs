using IndustrialLocationSystem.Model;
using IndustrialLocationSystem.Theme;
using IndustrialLocationSystem.UI.Base;
using ParamLib;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using TsLib;
using CommandManager = IndustrialLocationSystem.UI.Base.CommandManager;

namespace IndustrialLocationSystem
{
    /// <summary>
    /// ProjectUserControl.xaml 的交互逻辑
    /// </summary>
    public partial class ProjectUserControl : BaseSubView
    {
        private Menu _topMenu;
        private MainWindowUIViewModel? _viewModel;
        private ProjectInfo NewProjectInfo = null;

        public ProjectUserControl()
        {
            InitializeComponent();
        }

        public ProjectUserControl(Menu item, MainWindowUIViewModel model)
        {
            InitializeComponent();

            _topMenu = item;
            _viewModel = model;

            this.Loaded += ProjectUserControl_Loaded;
            this.Unloaded += ProjectUserControl_Unloaded;
        }

        private void ProjectUserControl_Unloaded(object sender, RoutedEventArgs e)
        {
            try
            {
                if (_topMenu != null)
                {
                    _topMenu.ItemsSource = null;
                    _topMenu?.Items?.Clear();
                    _topMenu.CommandBindings.Clear();
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error); //调用TsLib库
            }
        }

        private void ProjectUserControl_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                _topMenu?.Items?.Clear();
                _viewModel.ProjectViewModel.ProjectList.Clear();

                _topMenu.ItemsSource = _viewModel.ProjectViewModel.MenuListViewModel;

                List<string> projectList = _viewModel.MainControl.GetProjectList();
                //加载工程列表
                for (int i = 0; i < projectList.Count; i++)
                {
                    ProjectInfo pi = new() { ID = i, Name = projectList[i], NameModify = false, Remark = "", RemarkModify = false };

                    _viewModel.ProjectViewModel.ProjectList.Add(pi);
                }

                //绑定数据
                Project_ListView.ItemsSource = _viewModel.ProjectViewModel.ProjectList;

                //绑定事件
                _topMenu.CommandBindings.Add(new CommandBinding(CommandManager.Menu_ItemOnSelectedCommand, OnClicMenuItemHandler));

                _viewModel.ProjectViewModel.SetName(ILSTheme.GetString("menu_projectAdd"));//修改按钮名称
                _viewModel.ProjectViewModel.SetNameByIndex(1, ILSTheme.GetString("menu_projectCopy"));//
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error); //调用TsLib库
            }
        }

        private bool clickmodeladd = true; private int selectindex = -1;

        private void OnClicMenuItemHandler(object sender, ExecutedRoutedEventArgs executedRoutedEventArgs)
        {
            try
            {
                if (executedRoutedEventArgs.Parameter is MenuItemViewModel model && _viewModel != null && _viewModel.MainControl != null)
                {
                    if (String.Equals(model.Name, ILSTheme.GetString("menu_projectAdd")))//新建
                    {
                        EnbleItemByIndex(1, false);
                        NewProjectInfo = new ProjectInfo() { ID = _viewModel.ProjectViewModel.ProjectList.Count, Name = "", NameModify = true, Remark = "", RemarkModify = true };

                        _viewModel.ProjectViewModel.ProjectList.Add(NewProjectInfo);

                        _viewModel.ProjectViewModel.SetName(ILSTheme.GetString("menu_projectSave"));//

                        //滚动条滚到最后
                        Project_ListView.ScrollIntoView(Project_ListView.Items[Project_ListView.Items.Count - 1]);
                        clickmodeladd = true;
                    }
                    else if (String.Equals(model.Name, ILSTheme.GetString("menu_projectCopy")))
                    {
                        NewProjectInfo = new ProjectInfo() { ID = _viewModel.ProjectViewModel.ProjectList.Count, Name = "", NameModify = true, Remark = "", RemarkModify = true };

                        _viewModel.ProjectViewModel.ProjectList.Add(NewProjectInfo);

                        _viewModel.ProjectViewModel.SetNameByIndex(1, ILSTheme.GetString("menu_projectSave"));//
                        EnbleItemByIndex(0, false);

                        var e = _viewModel.ProjectViewModel.ProjectList.Where(t => t.DeleteIsEnble == false).FirstOrDefault();
                        selectindex = _viewModel.ProjectViewModel.ProjectList.IndexOf(e);

                        //滚动条滚到最后
                        Project_ListView.ScrollIntoView(Project_ListView.Items[Project_ListView.Items.Count - 1]);
                        clickmodeladd = false;
                        TextBox textBoxInSelectedRow = null;

                        var cellContentPresenter = Project_ListView.ItemContainerGenerator.ContainerFromIndex(Project_ListView.Items.Count - 1) as ListViewItem;
                        if (cellContentPresenter != null)
                        {
                            textBoxInSelectedRow = FindVisualChild<TextBox>(cellContentPresenter);
                        }

                        //设置光标
                        if (textBoxInSelectedRow != null)
                        {
                            textBoxInSelectedRow.Focus();
                            //textBoxInSelectedRow.SelectAll(); // 选中文本框中的所有文本
                        }
                    }
                    else if (String.Equals(model.Name, ILSTheme.GetString("menu_projectSave")))//保存
                    {
                        Project_ListView.Focus();
                        if (clickmodeladd == true)
                        {
                            Param.CopyIniToProject();
                            if (AddProject())
                            {
                                if (_viewModel.MainControl.preoffline == false)
                                    _viewModel._tabManager.OnMenuItemClick(new MenuItem() { Header = ILSTheme.GetString("menu_s_jiao") ?? "示教" }, null);
                            }
                            else
                            {
                                //  _viewModel.MainControl.DeleteProject(name);
                                _viewModel.ProjectViewModel?.ProjectList.Remove(_viewModel.ProjectViewModel.ProjectList.Where(t => t.ID == Project_ListView.Items.Count - 1).LastOrDefault());
                            }

                            _viewModel.ProjectViewModel.SetName(ILSTheme.GetString("menu_projectAdd"));//修改按钮名称
                            EnbleItemByIndex(0, true);
                            EnbleItemByIndex(1, true);
                        }
                        else
                        {
                            if (CopyProject())
                            {
                                int index = Project_ListView.Items.Count - 1;
                                string name = _viewModel.ProjectViewModel.ProjectList[index].Name;

                                _viewModel.MainControl.Clearjiexu();

                                if (!_viewModel.MainControl.LoadProject(name))
                                {
                                    LogHelper.Event_LogShow("加载工程，读取示教数据失败！", true);  //调用TsLib库
                                }

                                _viewModel.MainPageViewModel.ProjectName = name;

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
                            }
                            else
                            {
                                _viewModel.ProjectViewModel?.ProjectList.Remove(_viewModel.ProjectViewModel.ProjectList.Where(t => t.ID == Project_ListView.Items.Count - 1).LastOrDefault());
                            }

                            _viewModel.ProjectViewModel.SetNameByIndex(1, ILSTheme.GetString("menu_projectCopy"));//
                            EnbleItemByIndex(0, true);
                            EnbleItemByIndex(1, true);
                        }

                        _viewModel.ProjectViewModel.ProjectList[_viewModel.ProjectViewModel.ProjectList.Count - 1].NameModify = false;
                        Project_ListView.ItemsSource = null;
                        Project_ListView.ItemsSource = _viewModel.ProjectViewModel.ProjectList;
                    }
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error); //调用TsLib库
            }
        }

        public static T FindVisualChild<T>(DependencyObject parent) where T : DependencyObject
        {
            if (parent == null) return null;

            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
            {
                DependencyObject child = VisualTreeHelper.GetChild(parent, i);

                if (child is T result)
                {
                    return result;
                }

                T childOfChild = FindVisualChild<T>(child);
                if (childOfChild != null)
                {
                    return childOfChild;
                }
            }

            return null;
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

        private bool AddProject()
        {
            bool res = true;
            try
            {
                if (string.IsNullOrEmpty(NewProjectInfo.Name) || string.IsNullOrWhiteSpace(NewProjectInfo.Name))
                {
                    MessageBox.Show("请输入工程名");
                    return false;
                }

                if (Param.ContainsInvalidCharacters(NewProjectInfo.Name)) //调用ParamLib库
                {
                    MessageBox.Show("工程名不能包含非法字符，只能包含数字，字母，连字符（-），下划线（_）");
                    return false;
                }

                if (NewProjectInfo.Name.Length > 50)
                {
                    MessageBox.Show("工程名长度不能超过50个字符");
                    return false;
                }

                if (NewProjectInfo.Name.IndexOf(" ") >= 0)
                {
                    MessageBox.Show("工程名中不能包含空格！");
                    return false;
                }

                if (_viewModel.ProjectViewModel.ProjectList.GroupBy(i => i.Name).Where(g => g.Count() > 1).Count() >= 1)
                {
                    MessageBox.Show("存在工程名称相同的工程名");
                    return false;
                }

                if (_viewModel.MainControl.CreateProject(NewProjectInfo.Name))
                {
                    NewProjectInfo = null;

                    //新建成功后当前位置修改为1
                    _viewModel.TechPageViewModel.TechParamsViewModel.StartPost = "1";

                    //MessageBox.Show("创建成功");
                }
                else
                {
                    res = false;
                    MessageBox.Show("创建失败");
                }
            }
            catch (Exception ex)
            {
                res = false;
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error); //调用TsLib库
            }

            return res;
        }

        private bool CopyProject()
        {
            bool res = true;

            try
            {
                if (string.IsNullOrEmpty(NewProjectInfo.Name) || string.IsNullOrWhiteSpace(NewProjectInfo.Name))
                {
                    MessageBox.Show("请输入工程名");
                    return false;
                }

                if (Param.ContainsInvalidCharacters(NewProjectInfo.Name))
                {
                    MessageBox.Show("工程名不能包含非法字符，只能包含数字，字母，连字符（-），下划线（_）");
                    return false;
                }

                if (NewProjectInfo.Name.Length > 50)
                {
                    MessageBox.Show("工程名长度不能超过50个字符");
                    return false;
                }

                if (NewProjectInfo.Name.IndexOf(" ") >= 0)
                {
                    MessageBox.Show("工程名中不能包含空格！");
                    return false;
                }

                if (_viewModel.ProjectViewModel.ProjectList.GroupBy(i => i.Name).Where(g => g.Count() > 1).Count() >= 1)
                {
                    MessageBox.Show("存在工程名称相同的工程名");
                    return false;
                }

                Param.Project = NewProjectInfo.Name;
                if (Param.CopyProject(_viewModel.ProjectViewModel.ProjectList[selectindex].Name))
                {
                    NewProjectInfo = null;

                    //新建成功后当前位置修改为1
                    _viewModel.TechPageViewModel.TechParamsViewModel.StartPost = "1";

                    //MessageBox.Show("创建成功");
                }
                else
                {
                    res = false;
                    MessageBox.Show("创建失败");
                }
            }
            catch (Exception ex)
            {
                res = false;
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error); //调用TsLib库
            }

            return res;
        }

        private void Button_Click_Del(object sender, RoutedEventArgs e)
        {
            try
            {
                this.Project_ListView.SelectedItem = ((Button)sender).DataContext;

                int selectIndex = this.Project_ListView.SelectedIndex;

                ProjectInfo pi = this.Project_ListView.SelectedItem as ProjectInfo;

                var name = pi.Name;
                int id = pi.ID;

                if (name == Param.Project && (NewProjectInfo == null || (NewProjectInfo != null && id != NewProjectInfo.ID))) //调用ParamLib库
                {
                    LogHelper.Event_LogShow("不能删除当前工程！", true, LogLevel.Warn); //调用TsLib库
                    Param.OnShowMessageBoxCallBack?.Invoke("不能删除当前工程!"); //调用ParamLib库
                    return;
                }

                if (NewProjectInfo != null && id == NewProjectInfo.ID)
                {
                    if (clickmodeladd)
                    {
                        //修改按钮名称为新建
                        _viewModel.ProjectViewModel.SetName(ILSTheme.GetString("menu_projectAdd"));//修改按钮名称
                        NewProjectInfo = null;
                        _viewModel.ProjectViewModel?.ProjectList.Remove(_viewModel.ProjectViewModel.ProjectList.Where(t => t.ID == id).FirstOrDefault());
                        EnbleItemByIndex(0, true);
                        EnbleItemByIndex(1, true);
                    }
                    else
                    {
                        _viewModel.ProjectViewModel.SetNameByIndex(1, ILSTheme.GetString("menu_projectCopy"));//
                        NewProjectInfo = null;
                        _viewModel.ProjectViewModel?.ProjectList.Remove(_viewModel.ProjectViewModel.ProjectList.Where(t => t.ID == id).FirstOrDefault());
                        EnbleItemByIndex(0, true);
                        EnbleItemByIndex(1, true);
                    }
                }
                else if (!string.IsNullOrWhiteSpace(name))
                {
                    if (MessageBox.Show($"确定删除项目 {name}？该操作无法撤销。", "注意", MessageBoxButton.OKCancel) == MessageBoxResult.OK)
                    {
                        _viewModel.MainControl.DeleteProject(name);
                        _viewModel.ProjectViewModel?.ProjectList.Remove(_viewModel.ProjectViewModel.ProjectList.Where(t => t.ID == id).FirstOrDefault());
                    }
                }
            }
            catch (IOException ioex)
            {
                LogHelper.Event_LogShow(ioex.ToString(), LogLevel.Error); //调用TsLib库
                if (ioex.ToString().Contains("being used by another process"))
                {
                    MessageBox.Show("您所删除的工程文件被别的进程占用，请关闭后再试");
                }
                else
                {
                    MessageBox.Show(ioex.ToString());
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error); //调用TsLib库
            }
        }

        private void Project_ListView_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            try
            {
                //保存以后才能点
                ListView projectlistview = sender as ListView;
                // if (projectlistview != null)
                // {
                int index = projectlistview.SelectedIndex;
                if (index < 0)
                {
                    return;
                }
                string name = _viewModel.ProjectViewModel.ProjectList[index].Name;
                //}

                _viewModel.MainControl.Clearjiexu();
                Param.CopyIniToProject();
                if (!_viewModel.MainControl.LoadProject(name))
                {
                    LogHelper.Event_LogShow("加载工程，读取示教数据失败！", true);  //调用TsLib库
                }

                _viewModel.MainPageViewModel.ProjectName = name;

                //Mainmodel.MainControl.InitMain();

                Param.IsChangeProject = true;
                //  _viewModel._tabManager.OnMenuItemClick(new MenuItem() { Header = ILSTheme.GetString("menu_zjm") ?? "主界面" }, null);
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
                if (Param.IsChangeProject)
                {
                    Param.ReNew();
                    _viewModel.MainControl.LoadData();
                    if (Param.IsNeedReConnectCamera)
                    {
                        Param.IsNeedReConnectCamera = false;
                        _viewModel.MainControl.updatecameraParam();
                    }
                    _viewModel.MainControl.UpdateAllCameraParam();
                    _viewModel.MainControl.UpdateLocateParam();
                }
                Project_ListView.ItemsSource = null;
                Project_ListView.ItemsSource = _viewModel.ProjectViewModel.ProjectList;
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), logLevel: LogLevel.Error);
            }
        }
    }
}
