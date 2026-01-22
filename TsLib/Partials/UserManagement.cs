using TsLib.DB.Sqlite.Entitys;

namespace TsLib;

public partial class MainControl
{
    #region user management

    public bool AddUser(string name, string password, string role)
    {
        try
        {
            bool b_Exist = false;

            //string cmd = "select * from Table_User";

            var users = dbClient?.client?.Queryable<Table_User>().ToList();

            foreach (var user in users)
            {
                string user_name = user.Name.Trim();
                string user_role = user.Role.Trim();

                if (user_name.Trim() == name)
                {
                    b_Exist = true;
                }
            }

            //db.Execute(cmd);

            //while (db.sdr.Read())
            //{
            //    string user_name = db.sdr["Name"].ToString().Trim();
            //    string user_role = db.sdr["Role"].ToString().Trim();

            //    if (user_name == name)
            //    {
            //        b_Exist = true;
            //    }
            //}

            if (!b_Exist)
            {
                Table_User user = new Table_User
                {
                    Name = name,
                    PassWD = password,
                    Role = role
                };

                dbClient?.client?.Insertable(user).ExecuteCommand();

                //db.sdr.Close();

                //cmd = "insert into [Table_User](Name,PassWD,Role)values ('" + name + "','" + password + "','" + role + "')";
                //db.Execute(cmd);

                //label2.Text = ("用户添加成功！！");
                LogHelper.Event_LogShow("用户添加成功！", true);
                GlobalData.publicData.b_Root = false;
            }
            else
            {
                //label2.Text = ("此用户已存在，请选择修改操作！");
                LogHelper.Event_LogShow("此用户已存在！", true);
                //comboBox_Limit.Focus();
                //db.sdr.Close();

                return false;
            }
        }
        catch (Exception ex)
        {
            //label2.Text = ("添加时出错：" + ex.Message);
            //txtUserName.Focus();

            LogHelper.Event_LogShow("添加用户时出错：" + ex.Message);

            //db.sdr.Close();
            return false;
        }

        return true;
    }

    public bool DeleteUser(string name)
    {
        try
        {
            bool b_Exist = false;

            var users = dbClient?.client?.Queryable<Table_User>().ToList();

            foreach (var user in users)
            {
                string user_name = user.Name.Trim();
                string user_role = user.Role.Trim();

                if (user_name.Trim() == name)
                {
                    b_Exist = true;
                }
            }

            //string cmd = "select * from Table_User";
            //db.Execute(cmd);

            //while (db.sdr.Read())
            //{
            //    string user_name = db.sdr["Name"].ToString().Trim();
            //    string user_role = db.sdr["Role"].ToString().Trim();

            //    if (user_name == name)
            //    {
            //        b_Exist = true;
            //    }
            //}

            if (b_Exist)
            {
                //db.sdr.Close();
                if (name != "admin")
                {
                    var data = dbClient?.client?.Queryable<Table_User>().Where(p => p.Name == name).First();
                    dbClient?.client?.Deleteable(data).ExecuteCommand();

                    //cmd = "delete from [Table_User] where Name='" + name + "'";
                    //db.Execute(cmd);

                    LogHelper.Event_LogShow("用户删除成功！", true);
                    //label2.Text = ("用户删除成功！！");

                    GlobalData.publicData.b_Root = false;
                }
                else
                {
                    //label2.Text = ("注意：系统管理员权限无法删除！！");
                    LogHelper.Event_LogShow("注意：系统管理员权限无法删除！", true);

                    return false;
                }
            }
            else
            {
                //label2.Text = ("注意：无此用户，请重新输入！！");
                LogHelper.Event_LogShow("注意：无此用户，请重新输入！", true);

                //txtUserName.Focus();
                //db.sdr.Close();

                return false;
            }
        }
        catch (Exception ex)
        {
            //label2.Text = ("报错：删除时出错：" + ex.Message);
            //txtUserName.Focus();

            LogHelper.Event_LogShow("报错：删除时出错：" + ex.Message);
            //db.sdr.Close();

            return false;
        }

        return true;
    }

    public bool UpdateUser(string name, string password, string role)
    {
        try
        {
            bool b_Exist = false;

            var users = dbClient?.client?.Queryable<Table_User>().ToList();

            foreach (var user in users)
            {
                string user_name = user.Name.Trim();

                if (user_name.Trim() == name)
                {
                    b_Exist = true;
                }
            }

            //string cmd = "select * from Table_User";
            //db.Execute(cmd);

            //while (db.sdr.Read())
            //{
            //    string user_name = db.sdr["Name"].ToString().Trim();
            //    if (user_name.Trim() == name)
            //    {
            //        b_Exist = true;
            //    }
            //}

            if (b_Exist)
            {
                //db.sdr.Close();

                //cmd = "update [Table_User] set PassWD='" + password + "',Role='" + role + "' where Name='" + name + "'";
                //db.Execute(cmd);

                var data = dbClient?.client?.Queryable<Table_User>().Where(p => p.Name == name).First();
                data.PassWD = password;
                data.Role = role;
                dbClient?.client?.Updateable(data).WhereColumns(x => new { x.Name }).ExecuteCommand();

                //label2.Text = ("用户修改成功！！");
                LogHelper.Event_LogShow("修改成功！", true);
                GlobalData.publicData.b_Root = false;
            }
            else
            {
                //label2.Text = ("无此用户，请重新输入！！");
                //txtUserName.Focus();

                LogHelper.Event_LogShow("无此用户，请重新输入！", true);
                //db.sdr.Close();

                return false;
            }
        }
        catch (Exception ex)
        {
            //label2.Text = ("修改时出错：" + ex.Message);
            //txtUserName.Focus();

            LogHelper.Event_LogShow("修改时出错：" + ex.Message, true);
            //db.sdr.Close();

            return false;
        }

        return true;
    }

    #endregion user management
}
