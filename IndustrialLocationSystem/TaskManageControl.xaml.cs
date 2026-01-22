using IndustrialLocationSystem.CSharpScript;
using IndustrialLocationSystem.Model;
using IndustrialLocationSystem.Theme;
using IndustrialLocationSystem.UI.Base;
using ParamLib;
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
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using TsLib;
using TsLib.ProcessControl.Communication;
using TsLib.ProcessControl.Process;
using CommandManager = IndustrialLocationSystem.UI.Base.CommandManager;

namespace IndustrialLocationSystem
{
    /// <summary>
    /// TaskManageControl.xaml 的交互逻辑
    /// </summary>
    public partial class TaskManageControl : BaseSubView
    {
        Menu _topMenu;
        MainWindowUIViewModel? _viewModel;
        TaskViewModel _recordTaskViewModel;

        public TaskManageControl(Menu item, MainWindowUIViewModel model)
        {
            InitializeComponent();

            _viewModel = model;
            _topMenu = item;
            _recordTaskViewModel = new TaskViewModel();

            this.Loaded += TaskManageControl_Loaded;
            this.Unloaded += TaskManageControl_Unloaded;
        }

        private void TaskManageControl_Unloaded(object sender, RoutedEventArgs e)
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

        private void TaskManageControl_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                _viewModel.MainControl.InitTask();
                _topMenu?.Items?.Clear();
                _topMenu.ItemsSource = _viewModel.TaskViewModel.MenuListViewModel;

                //加载任务列表
                //_viewModel.TaskViewModel.GetTaskList();
                //_recordTaskViewModel.GetTaskList();

                //绑定数据
                InputTaskListView.ItemsSource = _viewModel.TaskViewModel.InputTaskList;
                OutputTaskListView.ItemsSource = _viewModel.TaskViewModel.OutputTaskList;
                //绑定事件
                _topMenu.CommandBindings.Add(new CommandBinding(CommandManager.Menu_ItemOnSelectedCommand, OnClicMenuItemHandler));
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error); //调用TsLib库
            }
        }

        private void OnClicMenuItemHandler(object sender, ExecutedRoutedEventArgs e)
        {
            try
            {
                if (e.Parameter is MenuItemViewModel model && _viewModel != null && _viewModel.MainControl != null)
                {
                    if (String.Equals(model.Name, ILSTheme.GetString("menu_taskAdd")))//新增
                    {
                        TaskAdd();
                    }
                    else if (String.Equals(model.Name, ILSTheme.GetString("menu_taskSave")))// 保存
                    {
                        InputTaskListView.Focus();
                        OutputTaskListView.Focus();
                        TaskSave();
                    }
                    else if (String.Equals(model.Name, ILSTheme.GetString("CSharpScriptWindowName")))// 脚本
                    {
                        CSharpScriptWindow cSharpScriptWindow = new CSharpScriptWindow();
                        cSharpScriptWindow.resetRun += resetRun;
                        cSharpScriptWindow.ShowDialog();
                    }
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error); //调用TsLib库
            }
        }

        private void resetRun()
        {
            Task.Run(() => {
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

        private void TaskAdd()
        {
            try
            {
                if (TaskTabControl.SelectedIndex == (int)CommDataIOType.Input)
                {
                    int max = -1;

                    if (_viewModel.TaskViewModel.InputTaskList.Count > 0)
                    {
                        max = _viewModel.TaskViewModel.InputTaskList.OrderBy(t => t.ID).Max(t => t.ID);
                    }

                    TaskModel taskModel = new TaskModel()
                    {
                        ID = max + 1,
                        CommTagIDList = _viewModel.TaskViewModel.GetCommTagIDList()
                    };

                    _viewModel.TaskViewModel.InputTaskList.Add(taskModel);
                }
                else if (TaskTabControl.SelectedIndex == (int)CommDataIOType.Output)
                {
                    int max = -1;

                    if (_viewModel.TaskViewModel.OutputTaskList.Count > 0)
                    {
                        max = _viewModel.TaskViewModel.OutputTaskList.OrderBy(t => t.ID).Max(t => t.ID);
                    }

                    TaskModel taskModel = new TaskModel()
                    {
                        ID = max + 1,
                        CommTagIDList = _viewModel.TaskViewModel.GetCommTagIDList()
                    };

                    _viewModel.TaskViewModel.OutputTaskList.Add(taskModel);
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        private void TaskSave()
        {
            try
            {
                if (_viewModel.TaskViewModel.InputTaskList.Any(t => String.IsNullOrEmpty(t.CommDataType))
                    || _viewModel.TaskViewModel.OutputTaskList.Any(t => String.IsNullOrEmpty(t.CommDataType)))
                {
                    MessageBox.Show("数据类型不可以为空");
                    return;
                }

                if (_viewModel.TaskViewModel.InputTaskList.Any(t => String.IsNullOrEmpty(t.TaskName))
                    || _viewModel.TaskViewModel.OutputTaskList.Any(t => String.IsNullOrEmpty(t.TaskName)))
                {
                    MessageBox.Show("任务名不可以为空");
                    return;
                }

                if (_viewModel.TaskViewModel.InputTaskList.Any(t => String.IsNullOrEmpty(t.TargetValue))
                    || _viewModel.TaskViewModel.OutputTaskList.Any(t => String.IsNullOrEmpty(t.TargetValue)))
                {
                    MessageBox.Show("目标值不可以为空");
                    return;
                }

                if (_recordTaskViewModel.Equals(_viewModel.TaskViewModel))
                {
                    MessageBox.Show("没有需要保存的项");
                    return;
                }
                else
                {
                    _viewModel.TaskViewModel.SaveTaskList();
                    _viewModel.TaskViewModel.GetTaskList();//因为object类型 需要重新加载一下
                    _recordTaskViewModel.GetTaskList();
                    resetRun();

                    MessageBox.Show("保存成功");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("保存失败");
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        private void Button_Click_Del(object sender, RoutedEventArgs e)
        {
            try
            {
                if (TaskTabControl.SelectedIndex == (int)CommDataIOType.Input)
                {
                    this.InputTaskListView.SelectedItem = ((Button)sender).DataContext;
                    var taskModel = this.InputTaskListView.SelectedItem as TaskModel;
                    _viewModel.TaskViewModel.InputTaskList.Remove(taskModel);
                }
                else if (TaskTabControl.SelectedIndex == (int)CommDataIOType.Output)
                {
                    this.OutputTaskListView.SelectedItem = ((Button)sender).DataContext;
                    var taskModel = this.OutputTaskListView.SelectedItem as TaskModel;
                    _viewModel.TaskViewModel.OutputTaskList.Remove(taskModel);
                }

            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        private void ComboBox_SelectionChanged_CommTagID(object sender, SelectionChangedEventArgs e)
        {
            try
            {
                if (TaskTabControl.SelectedIndex == (int)CommDataIOType.Input)
                {
                    this.InputTaskListView.SelectedItem = ((ComboBox)sender).DataContext;
                    var taskModel = this.InputTaskListView.SelectedItem as TaskModel;
                    _viewModel.TaskViewModel.UpdateCommTagID(taskModel, CommDataIOType.Input);
                }
                else if (TaskTabControl.SelectedIndex == (int)CommDataIOType.Output)
                {
                    this.OutputTaskListView.SelectedItem = ((ComboBox)sender).DataContext;
                    var taskModel = this.OutputTaskListView.SelectedItem as TaskModel;
                    _viewModel.TaskViewModel.UpdateCommTagID(taskModel, CommDataIOType.Output);
                }

            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        private void ComboBox_SelectionChanged_CommDataTagID(object sender, SelectionChangedEventArgs e)
        {
            //try
            //{
            //    if (TaskTabControl.SelectedIndex == (int)CommDataIOType.Input)
            //    {
            //        this.InputTaskListView.SelectedItem = ((ComboBox)sender).DataContext;
            //        var taskModel = this.InputTaskListView.SelectedItem as TaskModel;
            //        _viewModel.TaskViewModel.UpdateCommDataTagID(taskModel, CommDataIOType.Input);
            //    }
            //    else if (TaskTabControl.SelectedIndex == (int)CommDataIOType.Output)
            //    {
            //        this.OutputTaskListView.SelectedItem = ((ComboBox)sender).DataContext;
            //        var taskModel = this.OutputTaskListView.SelectedItem as TaskModel;
            //        _viewModel.TaskViewModel.UpdateCommDataTagID(taskModel, CommDataIOType.Output);
            //    }

            //}
            //catch (Exception ex)
            //{
            //    LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            //}
        }
    }
}
