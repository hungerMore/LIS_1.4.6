using IndustrialLocationSystem.Model;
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
using TsLib;
using TsLib.ProcessControl.Communication;
using CommandManager = IndustrialLocationSystem.UI.Base.CommandManager;

namespace IndustrialLocationSystem
{
    public partial class CommTaskManageWindow : Window
    {
        CommInfoModel? _commInfoModel;
        public CommTaskManageWindow(CommInfoModel model)
        {
            InitializeComponent();

            _commInfoModel = model;
            //_topMenu = item;
            //_recordTaskViewModel = new TaskViewModel();

            this.Loaded += CommTaskManageWindow_Loaded;
            //this.Unloaded += TaskManageControl_Unloaded;
        }

        private void CommTaskManageWindow_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                //_viewModel.MainControl.InitTask();
                //_topMenu?.Items?.Clear();
                //_topMenu.ItemsSource = _viewModel.TaskViewModel.MenuListViewModel;

                ////加载任务列表
                //_viewModel.TaskViewModel.GetTaskList();
                //_recordTaskViewModel.GetTaskList();

                ////绑定数据
                //InputTaskListView.ItemsSource = _viewModel.TaskViewModel.InputTaskList;
                //OutputTaskListView.ItemsSource = _viewModel.TaskViewModel.OutputTaskList;
                //绑定事件
                //_topMenu.CommandBindings.Add(new CommandBinding(CommandManager.Menu_ItemOnSelectedCommand, OnClicMenuItemHandler));

                InputTaskListView.ItemsSource = _commInfoModel.InputCommTaskList;
                OutputTaskListView.ItemsSource = _commInfoModel.OutputCommTaskList;

                foreach(var item in _commInfoModel.InputCommTaskList)
                {
                    _commInfoModel.UpdateCommTagID(item, CommDataIOType.Input);
                }

                foreach (var item in _commInfoModel.OutputCommTaskList)
                {
                    _commInfoModel.UpdateCommTagID(item, CommDataIOType.Output);
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        private void CommTaskAdd()
        {
            try
            {
                if (TaskTabControl.SelectedIndex == (int)CommDataIOType.Input)
                {
                    int max = -1;

                    if (_commInfoModel.InputCommTaskList.Count > 0)
                    {
                        max = _commInfoModel.InputCommTaskList.OrderBy(t => t.ID).Max(t => t.ID);
                    }

                    CommTaskModel commTaskModel = new CommTaskModel()
                    {
                        ID = max + 1,
                        CommTagID = _commInfoModel.TagID,
                        CommTagIDList = _commInfoModel.GetCommTagIDList()
                    };

                    _commInfoModel.InputCommTaskList.Add(commTaskModel);
                }
                else if (TaskTabControl.SelectedIndex == (int)CommDataIOType.Output)
                {
                    int max = -1;

                    if (_commInfoModel.OutputCommTaskList.Count > 0)
                    {
                        max = _commInfoModel.OutputCommTaskList.OrderBy(t => t.ID).Max(t => t.ID);
                    }

                    CommTaskModel commTaskModel = new CommTaskModel()
                    {
                        ID = max + 1,
                        CommTagID = _commInfoModel.TagID,
                        CommTagIDList = _commInfoModel.GetCommTagIDList()
                    };

                    _commInfoModel.OutputCommTaskList.Add(commTaskModel);
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        private void Button_Click_Add(object sender, RoutedEventArgs e)
        {
            CommTaskAdd();
        }

        private void Button_Click_Del(object sender, RoutedEventArgs e)
        {
            try
            {
                if (TaskTabControl.SelectedIndex == (int)CommDataIOType.Input)
                {
                    this.InputTaskListView.SelectedItem = ((Button)sender).DataContext;
                    var taskModel = this.InputTaskListView.SelectedItem as CommTaskModel;
                    _commInfoModel.InputCommTaskList.Remove(taskModel);
                }
                else if (TaskTabControl.SelectedIndex == (int)CommDataIOType.Output)
                {
                    this.OutputTaskListView.SelectedItem = ((Button)sender).DataContext;
                    var taskModel = this.OutputTaskListView.SelectedItem as CommTaskModel;
                    _commInfoModel.OutputCommTaskList.Remove(taskModel);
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
                    var commTaskModel = this.InputTaskListView.SelectedItem as CommTaskModel;
                    _commInfoModel.UpdateCommTagID(commTaskModel, CommDataIOType.Input);
                }
                else if (TaskTabControl.SelectedIndex == (int)CommDataIOType.Output)
                {
                    this.OutputTaskListView.SelectedItem = ((ComboBox)sender).DataContext;
                    var commTaskModel = this.OutputTaskListView.SelectedItem as CommTaskModel;
                    _commInfoModel.UpdateCommTagID(commTaskModel, CommDataIOType.Output);
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        private void ComboBox_SelectionChanged_CommDataTagID(object sender, SelectionChangedEventArgs e)
        {
            try
            {
                if (TaskTabControl.SelectedIndex == (int)CommDataIOType.Input)
                {
                    this.InputTaskListView.SelectedItem = ((ComboBox)sender).DataContext;
                    var taskModel = this.InputTaskListView.SelectedItem as CommTaskModel;
                    _commInfoModel.UpdateCommTagID(taskModel, CommDataIOType.Input);
                }
                else if (TaskTabControl.SelectedIndex == (int)CommDataIOType.Output)
                {
                    this.OutputTaskListView.SelectedItem = ((ComboBox)sender).DataContext;
                    var taskModel = this.OutputTaskListView.SelectedItem as CommTaskModel;
                    _commInfoModel.UpdateCommTagID(taskModel, CommDataIOType.Output);
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }
    }
}
