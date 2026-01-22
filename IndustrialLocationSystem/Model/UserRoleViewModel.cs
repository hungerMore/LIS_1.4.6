using IndustrialLocationSystem.Theme;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;

using TsLib;  //调用TsLib库，其中log和UserManage功能不是必须的
using ParamLib; //调用ParamLib库
using TsLib.DB.Sqlite.Entitys;

namespace IndustrialLocationSystem.Model
{
    public partial class UserRoleViewModel : ObservableObject
    {
        public bool IsInUserRoleManage;//用户管理页面是否初始化

        public ObservableCollection<MenuItemViewModel>? MenuListViewModel;

        public List<UserInfo> NewUserInfoList;//新建用户列表

        [ObservableProperty]
        private ObservableCollection<UserInfo> userInfoList = new();

        private UserManage userManage = new();  //调用TsLib库

        public UserRoleViewModel()
        {
            MenuListViewModel = new();

            MenuListViewModel.Add(new MenuItemViewModel(ILSTheme.GetString("menu_roleAdd") ?? ""));
            MenuListViewModel.Add(new MenuItemViewModel(ILSTheme.GetString("menu_roleSave") ?? ""));
        }

        public int GetMenuIndex(string? name)
        {
            if (string.IsNullOrEmpty(name) || MenuListViewModel == null)
                return -1;

            IEnumerable<MenuItemViewModel>? models = MenuListViewModel.Where(x => String.Equals(x.Name, name));
            if (models != null)
            {
                var model = models.FirstOrDefault();

                if (model != null)
                {
                    return MenuListViewModel.IndexOf(model);
                }
            }
            return -1;
        }

        public bool Update(List<UserInfo> userInfos)
        {
            bool res = true;

            try
            {
                App.DbClient?.client?.Ado.BeginTran(System.Data.IsolationLevel.ReadCommitted); //重载指定事务的级别

                foreach (var user in userInfos)
                {
                    var data = App.DbClient?.client?.Queryable<Table_User>().Where(x => x.Name == user.UserName).First();

                    if (data != null)
                    {
                        data.PassWD = user.PassWord;
                        data.Role = user.Role;

                        App.DbClient?.client?.Updateable(data).WhereColumns(x => new { x.Name }).ExecuteCommand();
                    }
                    else
                    {
                        Table_User addUser = new Table_User()
                        {
                            Name = user.UserName,
                            PassWD = user.PassWord,
                            Role = user.Role
                        };

                        App.DbClient?.client?.Insertable(addUser).ExecuteCommand();
                    }
                }

                App.DbClient?.client?.Ado.CommitTran();
            }
            catch (Exception ex)
            {
                res = false;

                App.DbClient?.client?.Ado.RollbackTran();

                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);  //调用TsLib库
            }

            return res;
        }

        public void GetUserList()
        {
            try
            {
                DataSet ds = userManage.GetUserList();
                UserInfoList.Clear();

                if (ds == null)
                {
                    return;
                }

                if (ds.Tables.Count > 0 && ds.Tables[0].Rows.Count > 0)
                {
                    int i = 0;
                    foreach (DataRow dr in ds.Tables[0].Rows)
                    {
                        if (string.IsNullOrWhiteSpace(dr["Name"]?.ToString()) || string.IsNullOrWhiteSpace(dr["Role"].ToString()) || string.IsNullOrWhiteSpace(dr["PassWD"].ToString()))
                        {
                            continue;
                        }

                        UserInfo userInfo = new UserInfo
                        {
                            UserName = dr["Name"].ToString().Trim(),
                            Role = dr["Role"].ToString().Trim(),
                            PassWord = dr["PassWD"].ToString().Trim(),
                            ID = i++
                        };
                        userInfo.RoleID = Param.RoleList.IndexOf(userInfo.Role); //调用ParamLib库

                        //如果当前用户是管理员
                        if (Param.UserRole.Equals(Param.RoleList[0])) //调用ParamLib库
                        {
                            userInfo.IsRoleEditAllowed = true;
                            userInfo.IsDelEnable = true;
                        }
                        else
                        {
                            userInfo.IsRoleEditAllowed = false;
                            userInfo.IsDelEnable = false;
                        }

                        if (userInfo.UserName.Equals(Param.UserName, StringComparison.OrdinalIgnoreCase)) //调用ParamLib库
                        {
                            userInfo.IsRoleEditAllowed = false;
                            userInfo.IsDelEnable = false;
                        }

                        UserInfoList.Add(userInfo);
                    }
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);  //调用TsLib库
            }
        }

        public void SetButtonEnable(string? name, bool enable)
        {
            if (string.IsNullOrEmpty(name))
                return;
            IEnumerable<MenuItemViewModel>? models = MenuListViewModel?.Where(x => String.Equals(x.Name, name));
            if (models != null)
            {
                var model = models.FirstOrDefault();
                if (model != null)
                    model.IsEnable = enable;
            }
        }

        public bool Delete(UserInfo selectItem)
        {
            bool res = true;
            try
            {
                string sql = $"delete from Table_User where name='{selectItem.UserName}'";

                res = userManage.Delete(sql);
            }
            catch (Exception ex)
            {
                res = false;
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);  //调用TsLib库
                res = false;
                LogHelper.Event_LogShow(ex.Message, LogLevel.Error);  //调用TsLib库
            }

            return res;
        }
    }

    public partial class UserInfo : ObservableObject
    {
        /// <summary>
        /// 当前用户角色是否允许修改
        /// </summary>
        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsEditEnable))]
        private bool isRoleEditAllowed = true;

        [ObservableProperty]
        private bool isDelEnable = true;

        /// <summary>
        /// 只有用户权限允许，且当前行未处于修改状态时，才允许编辑
        /// </summary>
        public bool IsEditEnable => IsRoleEditAllowed && !Modify;

        [ObservableProperty]
        private int iD;

        /// <summary>
        /// 当前项目是否处于修改状态
        /// </summary>
        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsEditEnable))]
        private bool modify = false;//修改标志

        /// <summary>
        /// 当前项是否被修改过
        /// </summary>
        public bool IsModified { get; set; } = false;

        [ObservableProperty]
        private string userName;

        [ObservableProperty]
        private bool userNameModify = false;

        [ObservableProperty]
        private string passWord;

        [ObservableProperty]
        private bool passWordModify = false;

        [ObservableProperty]
        private int roleID;

        [ObservableProperty]
        private string role;

        [ObservableProperty]
        private bool roleModify = false;
    }
}
