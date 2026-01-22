using IndustrialLocationSystem.Model;
using IndustrialLocationSystem.Theme;
using IndustrialLocationSystem.UI.Base;
using Microsoft.Xaml.Behaviors;
using ParamLib;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using TsLib;
using CommandManager = IndustrialLocationSystem.UI.Base.CommandManager;

namespace IndustrialLocationSystem
{
    /// <summary>
    /// RoleUserControl.xaml 的交互逻辑
    /// </summary>
    public partial class RoleUserControl : BaseSubView
    {
        /// <summary>
        /// 新增
        /// </summary>
        private const string roleAdd = "menu_roleAdd";
        /// <summary>
        /// 保存
        /// </summary>
        private const string roleSave = "menu_roleSave";

        Menu _topMenu;
        MainWindowUIViewModel? _viewModel;

        public RoleUserControl(Menu item, MainWindowUIViewModel model)
        {
            InitializeComponent();

            _viewModel = model;
            _topMenu = item;
            this.Loaded += RoleUserControl_Loaded;
            this.Unloaded += RoleUserControl_Unloaded;
        }

        private void RoleUserControl_Unloaded(object sender, RoutedEventArgs e)
        {
            try
            {
                _topMenu.ItemsSource = null;
                _topMenu?.Items?.Clear();
                _topMenu.CommandBindings.Clear();

                _viewModel.UserRoleViewModel.IsInUserRoleManage = false;
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        private void RoleUserControl_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                _topMenu?.Items?.Clear();
                _viewModel.UserRoleViewModel.UserInfoList.Clear();

                _topMenu.ItemsSource = _viewModel.UserRoleViewModel.MenuListViewModel;

                //加载用户列表
                _viewModel.UserRoleViewModel.GetUserList();

                //绑定数据
                RoleListView.ItemsSource = _viewModel.UserRoleViewModel.UserInfoList;

                //绑定事件
                _topMenu.CommandBindings.Add(new CommandBinding(CommandManager.Menu_ItemOnSelectedCommand, OnClicMenuItemHandler));

                _viewModel.UserRoleViewModel.NewUserInfoList = new List<UserInfo>();

                _viewModel.UserRoleViewModel.IsInUserRoleManage = true;

                if (Param.UserRole.Equals(Param.RoleList[0])) //调用ParamLib库
                {
                    EnableMunuItemByName(ILSTheme.GetString(roleAdd), true);
                    EnableMunuItemByName(ILSTheme.GetString(roleSave), true);
                }
                else
                {
                    EnableMunuItemByName(ILSTheme.GetString(roleAdd), false);
                    EnableMunuItemByName(ILSTheme.GetString(roleSave), false);
                }

            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }

        }

        private void EnableMenuItemByIndex(int index, bool isEnable)
        {
            if (_topMenu != null && index > -1)
            {
                var menu = _topMenu.ItemContainerGenerator.ContainerFromIndex(index) as MenuItem;
                if (menu != null && _viewModel != null && _viewModel.UserRoleViewModel != null)
                {
                    Dispatcher.Invoke(() =>
                    {
                        menu.IsEnabled = isEnable;
                    });
                }
            }
        }

        private void EnableMunuItemByName(string? name, bool isEnable)
        {
            if (!String.IsNullOrEmpty(name))
            {
                var index = _viewModel?.UserRoleViewModel?.GetMenuIndex(name);
                if (index != null)
                    EnableMenuItemByIndex((int)index, isEnable);
            }

        }

        private void OnClicMenuItemHandler(object sender, ExecutedRoutedEventArgs e)
        {
            try
            {
                if (e.Parameter is MenuItemViewModel model && _viewModel != null && _viewModel.MainControl != null)
                {
                    if (String.Equals(model.Name, ILSTheme.GetString(roleAdd)))//新增
                    {
                        UserAdd();
                    }
                    else if (String.Equals(model.Name, ILSTheme.GetString(roleSave)))// 保存
                    {
                        RoleListView.Focus();
                        UserSave();
                    }

                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        private void UserSave()
        {
            try
            {
                var newUserInfoList = _viewModel!.UserRoleViewModel!.NewUserInfoList;
                if (newUserInfoList.Count <= 0 && _viewModel.UserRoleViewModel.UserInfoList.FirstOrDefault(t => t.Modify == true) == null)
                {
                    MessageBox.Show("没有需要保存的项", "提示");
                    return;
                }

                if (newUserInfoList.Any(t => String.IsNullOrEmpty(t.UserName)) || _viewModel.UserRoleViewModel.UserInfoList.Any(t => String.IsNullOrEmpty(t.UserName)))
                {

                    MessageBox.Show("用户名不可以为空", "提示");
                    return;
                }

                if (newUserInfoList.Any(t => String.IsNullOrEmpty(t.PassWord)) || _viewModel.UserRoleViewModel.UserInfoList.Any(t => String.IsNullOrEmpty(t.PassWord)))
                {

                    MessageBox.Show("密码不可以为空", "提示");
                    return;
                }

                //
                if (_viewModel.UserRoleViewModel.UserInfoList.GroupBy(t => t.UserName.ToLower().Trim()).Any(t => t.Count() > 1))
                {
                    MessageBox.Show("用户名(不区分大小写)不可以重复", "提示");
                    return;
                }

                //用户名和密码不能有空格
                if (newUserInfoList.Any(t => t.PassWord.Contains(' ') || t.UserName.Contains(' ')) || _viewModel.UserRoleViewModel.UserInfoList.Any(t => t.PassWord.Contains(' ') || t.UserName.Contains(' ')))
                {

                    MessageBox.Show("用户名和密码不可以有空格", "提示");
                    return;
                }

                //用户名密码长度不能大于10
                if (newUserInfoList.Any(t => t.PassWord.Length > 10 || t.UserName.Length > 10) || _viewModel.UserRoleViewModel.UserInfoList.Any(t => t.PassWord.Length > 10 || t.UserName.Length > 10))
                {

                    MessageBox.Show("用户名或密码长度不能大于10", "提示");
                    return;
                }

                var modifiedUserList = _viewModel.UserRoleViewModel.UserInfoList.Where(ui => ui.IsModified).ToList();

                if (_viewModel.UserRoleViewModel.Update(modifiedUserList))
                {
                    MessageBox.Show("保存成功");
                    //加载用户
                    _viewModel.UserRoleViewModel.GetUserList();
                    //保存成功清空
                    newUserInfoList.Clear();
                }
                else
                {
                    MessageBox.Show("保存出错");
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        private void UserAdd()
        {
            try
            {
                int max = 0;
                if (_viewModel.UserRoleViewModel.UserInfoList.Count > 0)
                {
                    max = _viewModel.UserRoleViewModel.UserInfoList.Max(t => t.ID);
                }

                // 将其他行置为非编辑状态
                foreach (var item in _viewModel.UserRoleViewModel.UserInfoList)
                {
                    item.Modify = false;
                    item.UserNameModify = false;
                    item.PassWordModify = false;
                    item.RoleModify = false;
                }

                var info = new UserInfo
                {
                    ID = max + 1,
                    UserName = "",
                    Modify = true,
                    IsRoleEditAllowed = Param.UserRole.Equals(Param.RoleList[0]),
                    UserNameModify = true,
                    PassWordModify = true,
                    RoleModify = true,
                    IsModified = true // 新增的行一定作为修改过的行，从而参与保存
                };

                _viewModel.UserRoleViewModel.NewUserInfoList.Add(info);
                _viewModel.UserRoleViewModel.UserInfoList.Add(info);
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        private void Button_Click_Modify(object sender, RoutedEventArgs e)
        {
            try
            {
                this.RoleListView.SelectedItem = ((Button)sender).DataContext;
                var userInfoList = _viewModel.UserRoleViewModel.UserInfoList;

                // 将其他行置为非编辑状态
                foreach (var row in userInfoList)
                {
                    row.Modify = false;
                    row.UserNameModify = false;
                    row.PassWordModify = false;
                    row.RoleModify = false;
                }

                int selectIndex = this.RoleListView.SelectedIndex;
                userInfoList[selectIndex].IsModified = true;
                userInfoList[selectIndex].Modify = true;
                //名字不可修改
                userInfoList[selectIndex].RoleModify = true;
                userInfoList[selectIndex].PassWordModify = true;
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        private void Button_Click_Del(object sender, RoutedEventArgs e)
        {
            try
            {
                this.RoleListView.SelectedItem = ((Button)sender).DataContext;
                var userInfo = this.RoleListView.SelectedItem as UserInfo;

                if (userInfo.UserName.ToLower().Equals(Param.UserName.ToLower()) && (_viewModel.UserRoleViewModel.NewUserInfoList == null || (_viewModel.UserRoleViewModel.NewUserInfoList != null && _viewModel.UserRoleViewModel.NewUserInfoList.IndexOf(userInfo) < 0)))
                {
                    MessageBox.Show("不能删除当前已登录的用户");
                    return;
                }

                if (_viewModel.UserRoleViewModel.NewUserInfoList != null && _viewModel.UserRoleViewModel.NewUserInfoList.IndexOf(userInfo) >= 0)
                {
                    _viewModel.UserRoleViewModel.NewUserInfoList.Remove(userInfo);
                    _viewModel.UserRoleViewModel.UserInfoList.Remove(userInfo);
                    return;
                }


                if (MessageBox.Show($"确认删除用户 {userInfo.UserName}？该操作不可撤销。", "注意", MessageBoxButton.OKCancel) == MessageBoxResult.OK)
                {
                    if (_viewModel.UserRoleViewModel.Delete(userInfo))
                    {
                        MessageBox.Show("删除成功");
                        _viewModel.UserRoleViewModel.NewUserInfoList.Remove(userInfo);
                        _viewModel.UserRoleViewModel.UserInfoList.Remove(userInfo);
                    }
                    else
                    {
                        MessageBox.Show("删除出错");
                    }
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }
    }

    public static class PasswordBoxHelper
    {
        public static string GetPassword(DependencyObject obj)
        {
            return (string)obj.GetValue(PasswordProperty);
        }

        public static void SetPassword(DependencyObject obj, string value)
        {
            obj.SetValue(PasswordProperty, value);
        }

        public static readonly DependencyProperty PasswordProperty =
            DependencyProperty.RegisterAttached("Password", typeof(string), typeof(PasswordBoxHelper), new PropertyMetadata("", OnPasswordPropertyChanged));

        private static void OnPasswordPropertyChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
        {
            var box = sender as PasswordBox;
            string password = (string)e.NewValue;
            if (box != null && box.Password != password)
            {
                box.Password = password;
            }
        }
    }

    public class PasswordBoxBehavior : Behavior<PasswordBox>
    {
        protected override void OnAttached()
        {
            AssociatedObject.PasswordChanged += OnPasswordChanged;
        }

        protected override void OnDetaching()
        {
            AssociatedObject.PasswordChanged -= OnPasswordChanged;
        }

        private static void OnPasswordChanged(object sender, RoutedEventArgs e)
        {
            var box = sender as PasswordBox;
            if (box == null) return;
            string password = PasswordBoxHelper.GetPassword(box);
            if (box.Password != password)
            {
                PasswordBoxHelper.SetPassword(box, box.Password);
            }
        }
    }
}
