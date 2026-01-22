using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using System.Data;
using System.Data.SqlClient;
using ParamLib;
using TsLib.DB;
using TsLib.DB.Sqlite;
using TsLib.DB.SqlServer;
using TsLib.DB.Sqlite.Entitys;

namespace TsLib
{
    public class Login
    {
        DBCommand? db;

        DBClient? dbClient;

        bool b_checked = false;
        string current_user_role = "";

        private bool licenseChecked = false;

        public bool licenseChecking()
        {
            LicenseManager LicenseManager = new LicenseManager();
            var licenseRes = LicenseManager.isLicense();
            if (licenseRes.ret != 0)
            {
                licenseChecked = false;

                LogHelper.Event_LogShow("license检查失败, 初始化失败！");
            }
            else
            {
                licenseChecked = true;
            }

            return licenseChecked;
        }

        public bool Init(string user, string password)
        {
            bool isChecked = licenseChecking();
            if (!isChecked)
            {
                return false;
            }

            db = new DBCommand();
            bool ret = db.Open(user, password);
            if (!ret)
                return false;

            return true;
        }

        public bool Init()
        {
            bool isChecked = licenseChecking();
            if (!isChecked)
            {
                return false;
            }



            //db = new DBCommand();
            //bool ret = db.Open();
            //if (!ret)
            //    return false;

            //return true;

            if (dbClient == null)
            {
                dbClient = DBClient.GetInstance();
            }


            return false;
        }

       

        public bool Checking(string user, string password)
        {
            var result = dbClient?.client?.Queryable<Table_User>().Where(x => x.Name == user && x.PassWD == password).First();

            if (result != null)
            {
                current_user_role = result.Role.Trim() ?? "操作员";

                b_checked = true;

                return true;
            }

            return false;


            //string command = "select * from Table_User where Name='" + user + "' and PassWD='" + password + "' collate Chinese_PRC_CS_AS ";
            //db?.Execute(command);
            //bool b_check = db?.sdr?.Read() ?? false;
            //if (b_check)
            //{
            //    current_user_role = db?.sdr?.GetString(db.sdr.GetOrdinal("Role")).Trim() ?? "操作员";

            //    b_checked = true;
            //    db?.Close();

            //    return true;
            //}

            //db?.Close();
            //return false;

        }

        public string? GetRole()
        {
            if (b_checked)
                return current_user_role;
            else
                return null;
        }

        public bool Deinit()
        {

            if (db?.IsOpen ?? false)
            {
                db.Close();
            }

            return true;
        }
    }
}
